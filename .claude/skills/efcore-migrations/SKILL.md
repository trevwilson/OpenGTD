---
name: efcore-migrations
description: Use when working with EF Core migrations - adding, removing, applying, or troubleshooting database schema changes. Ensures CLI tools are used correctly and migrations are never manually edited after application.
---

# EF Core Migrations

This skill covers EF Core migrations for this PostgreSQL-backed .NET application. **Always use CLI commands** - never hand-write migrations.

## Before Starting: Get Current Docs

Use Context7 MCP to check current EF Core documentation:

```
1. mcp__context7__resolve-library-id with libraryName="Entity Framework Core"
2. mcp__context7__query-docs with libraryId="/dotnet/entityframework.docs" and your specific question
```

## Essential CLI Commands

### Adding Migrations

```bash
# Generate a migration from model changes
dotnet ef migrations add <MigrationName> --project src/OpenGTD

# Example: after adding a new property to an entity
dotnet ef migrations add AddUserEmailColumn --project src/OpenGTD
```

**Always review the generated migration before applying it.**

### Applying Migrations

```bash
# Apply all pending migrations
dotnet ef database update --project src/OpenGTD

# Apply up to a specific migration
dotnet ef database update <MigrationName> --project src/OpenGTD
```

### Removing Migrations

```bash
# Remove the last unapplied migration (safe - just deletes files)
dotnet ef migrations remove --project src/OpenGTD
```

**Only works if migration hasn't been applied to any database.**

### Listing Migrations

```bash
# Show all migrations and their status
dotnet ef migrations list --project src/OpenGTD
```

### Dropping Database (Dev Only)

```bash
# Drop the database entirely
dotnet ef database drop --force --project src/OpenGTD
```

## Critical Rules

### 1. NEVER Edit Applied Migrations

Once a migration has been applied to ANY database (dev, test, prod), **never modify it**. Instead:

1. Create a new migration to make corrections
2. If you must "undo", create a migration that reverses the changes

### 2. ALWAYS Review Generated Migrations

EF Core generates migrations automatically, but they may need adjustment:

```bash
# After running migrations add, ALWAYS:
cat src/OpenGTD/Infrastructure/Migrations/*_<MigrationName>.cs
```

Look for:
- Correct table/column names
- Appropriate column types for PostgreSQL
- Sensible index and constraint names
- Data loss warnings (column drops, type changes)

### 3. Database-Specific Limitations

PostgreSQL cannot automatically cast between incompatible types. These require **DROP/CREATE** instead of ALTER:

| From | To | Can ALTER? |
|------|-----|------------|
| `int` | `bigint` | Yes |
| `varchar(50)` | `varchar(100)` | Yes |
| `int` | `uuid` | **NO** |
| `string` | `int` | **NO** |
| `datetime` | `string` | **NO** |

**When EF generates AlterColumn for incompatible types:**
1. The migration will fail at runtime
2. You must manually rewrite to DROP table/column and CREATE with new type
3. This means data loss - plan accordingly

### 4. Handle Seed Data Changes

When changing ID types or primary keys, seed data must be updated:

```csharp
// Old seed data must be deleted first, then new data inserted
migrationBuilder.DeleteData(table: "Contexts", keyColumn: "Id", keyValue: 1);
migrationBuilder.InsertData(table: "Contexts",
    columns: new[] { "Id", "Name" },
    values: new object[] { new Guid("..."), "computer" });
```

## Common Scenarios

### Adding a New Property

```bash
# 1. Add property to entity class
# 2. Generate migration
dotnet ef migrations add AddPropertyName --project src/OpenGTD

# 3. Review generated migration
# 4. Apply
dotnet ef database update --project src/OpenGTD
```

### Renaming a Column

EF Core doesn't auto-detect renames. The generated migration will DROP + ADD, losing data.

**Option 1:** Let EF drop/add (data loss OK):
```bash
dotnet ef migrations add RenameColumn --project src/OpenGTD
```

**Option 2:** Edit migration to use RenameColumn (preserves data):
```csharp
// Replace the generated DropColumn + AddColumn with:
migrationBuilder.RenameColumn(
    name: "OldName",
    table: "MyTable",
    newName: "NewName");
```

### Breaking Type Changes (int to uuid)

This CANNOT be done with AlterColumn in PostgreSQL. Options:

**Option A: Fresh start (dev only, no important data)**
```bash
dotnet ef database drop --force --project src/OpenGTD
dotnet ef database update --project src/OpenGTD
```

**Option B: Manual migration with DROP/CREATE**

The migration must:
1. Drop dependent tables (FKs) in reverse order
2. Drop the table with the column
3. Recreate all tables with new column types
4. Re-insert any seed data

### Fixing a Bad Migration

If you've already applied a broken migration:

```bash
# 1. Create a migration to fix/reverse the issue
dotnet ef migrations add FixPreviousMigration --project src/OpenGTD

# 2. Apply the fix
dotnet ef database update --project src/OpenGTD
```

**Never delete an applied migration from the Migrations folder.**

## Test Database Handling

The test suite uses Testcontainers with container reuse. When migrations change significantly:

- Tests auto-detect `42P07` (table exists) errors
- The test database is automatically dropped and recreated
- See `ServiceTestBase.cs` for the resilience logic

## Troubleshooting

### "relation already exists" (42P07)

Migration trying to CREATE a table that exists. Causes:
- Migration history out of sync with actual schema
- Container reused from previous test run with different schema

**Fix:** Drop database and re-apply migrations, or let the app's startup resilience handle it.

### "column cannot be cast automatically to type X" (42804)

PostgreSQL can't convert the column type. You need DROP/CREATE, not ALTER.

**Fix:** Rewrite migration to drop and recreate the table/column.

### Migration shows as applied but schema is wrong

The `__EFMigrationsHistory` table has the migration ID, but the actual schema doesn't match.

**Cause:** Someone edited an applied migration, or migration was marked applied without running.

**Fix:**
1. Drop database: `dotnet ef database drop --force --project src/OpenGTD`
2. Re-apply: `dotnet ef database update --project src/OpenGTD`

## Quick Reference

| Task | Command |
|------|---------|
| Add migration | `dotnet ef migrations add <Name> --project src/OpenGTD` |
| Apply migrations | `dotnet ef database update --project src/OpenGTD` |
| Remove last (unapplied) | `dotnet ef migrations remove --project src/OpenGTD` |
| List all migrations | `dotnet ef migrations list --project src/OpenGTD` |
| Drop database | `dotnet ef database drop --force --project src/OpenGTD` |
| Generate SQL script | `dotnet ef migrations script --project src/OpenGTD` |
