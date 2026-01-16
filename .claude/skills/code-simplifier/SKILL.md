---
name: code-simplifier
description: Use when code has been written and needs simplification for clarity and maintainability. Focuses on recently modified code. Works with any language.
---

# Code Simplifier

Simplify and refine code for clarity, consistency, and maintainability while preserving all functionality. Language-agnostic.

## Core Principle

**Preserve functionality exactly.** Only change HOW code does something, never WHAT it does.

## Step 1: Identify Scope

Focus on recently modified code unless instructed otherwise:
- Check `git diff HEAD` for uncommitted changes
- Or review files mentioned in conversation

## Step 2: Check Project Standards

Read CLAUDE.md files in the project for established conventions. Apply those standards - don't impose external opinions.

If no CLAUDE.md exists, infer conventions from surrounding code.

## Step 3: Apply Universal Simplifications

**Reduce complexity:**
- Flatten deep nesting (extract early returns, invert conditions)
- Replace nested ternaries with if/else or switch
- Break long functions into focused pieces (only if genuinely clearer)

**Eliminate redundancy:**
- Remove dead code and unused variables
- Consolidate duplicate logic
- Remove comments that describe obvious code

**Improve readability:**
- Use clear, descriptive names
- Group related logic together
- Prefer explicit over clever

**Maintain balance - DON'T:**
- Create "clever" one-liners that are hard to parse
- Over-abstract (premature helpers for one-time operations)
- Combine unrelated concerns to reduce line count
- Remove helpful abstractions that aid understanding

## Step 4: Verify

Before committing changes:
- Functionality unchanged?
- Code actually simpler, not just shorter?
- Matches project conventions?

## Output

For each simplification:
```
File:line - What changed - Why it's simpler
```

## Examples

**Good simplification:**
```python
# Before
if condition:
    if other_condition:
        do_thing()

# After
if not condition:
    return
if not other_condition:
    return
do_thing()
```

**Bad simplification (don't do this):**
```javascript
// Before - clear
const isValid = user && user.active && user.verified;

// After - "clever" but harder to read
const isValid = !!(user?.active && user?.verified);
```

## Anti-patterns to Fix

| Pattern | Fix |
|---------|-----|
| Arrow hell (3+ levels) | Extract to named functions |
| Boolean parameters | Use options object or separate functions |
| Stringly-typed | Use enums/constants |
| Copy-paste with tweaks | Extract common logic |
| Giant switch/if-else | Polymorphism or lookup table |

## When NOT to Simplify

- Performance-critical code (measure first)
- Generated code
- External library wrappers (match their style)
- Code about to be deleted
