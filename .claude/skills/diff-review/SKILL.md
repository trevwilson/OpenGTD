---
name: diff-review
description: Use when reviewing local git changes without GitHub PRs - supports arbitrary diff specs like "last 5 commits", "branch vs main", "HEAD~3..HEAD", or uncommitted changes
---

# Diff-Based Code Review

Review arbitrary git changes locally. No GitHub, no PRs, no remote access required.

## Step 1: Parse the Diff Specification

Convert user input to a git diff range:

| User says | Git command |
|-----------|-------------|
| (nothing) | `git diff HEAD` (uncommitted) |
| `--staged` | `git diff --cached` |
| `last N commits` / `HEAD~N` | `git diff HEAD~N..HEAD` |
| `branchname` | `git diff $(git merge-base HEAD branchname)..branchname` |
| `branch vs main` | `git diff $(git merge-base main branch)..branch` |
| `branch1..branch2` | `git diff branch1..branch2` |
| `sha1..sha2` | `git diff sha1..sha2` |

Run `git diff --stat [range]` to get file list and line counts.
Run `git diff [range]` to get the actual changes.

## Step 2: Find CLAUDE.md Files

Use Glob to find CLAUDE.md files in:
- Repository root
- Parent directories of any changed files

Only rules from CLAUDE.md files that share a path with changed files apply.

## Step 3: Parallel Review Agents

Launch these agents in parallel using the Task tool:

1. **CLAUDE.md compliance** (sonnet): Check changes against relevant CLAUDE.md rules
2. **Bug detection** (opus): Look for obvious bugs, logic errors, missing error handling
3. **Security scan** (opus): Check for vulnerabilities in changed code only

**Issue categories:**

| Category | Confidence | Examples |
|----------|------------|----------|
| **Critical** | Certain | Won't compile, clear logic error, security vulnerability |
| **Important** | High | CLAUDE.md violation (quote rule), missing error handling |
| **Potential** | Medium | "If X is ever null here...", race condition under load |
| **Suggestion** | N/A | Better approach exists, refactoring opportunity |

Flag issues at appropriate confidence levels. Equivocate when uncertain - "this could be a problem if..." is valuable feedback.

**DO NOT flag:**
- Style preferences (unless CLAUDE.md specifies)
- Issues outside the diff
- Pre-existing problems

## Step 4: Validate Flagged Issues

For each issue found, spawn a validation agent to confirm:
- Is this actually an issue, or a false positive?
- Can we verify it from the diff context alone?
- Does the CLAUDE.md rule actually apply to this file?

Filter out anything that can't be validated with high confidence.

## Step 5: Output the Review

```markdown
## Code Review: [diff spec]

**Files changed:** N files, +X/-Y lines

### Strengths
[What's well done - be specific with file:line refs]

### Issues

#### Critical (Must Fix)
[Bugs, security issues, broken functionality - high confidence]

#### Important (Should Fix)
[CLAUDE.md violations, logic problems, missing handling]

#### Potential Issues
[Worth investigating - "if X happens, this could...", edge cases, race conditions]

#### Suggestions
[Better approaches, refactoring opportunities, improvements]

**For each issue:**
- File:line reference
- What's wrong
- Why it matters
- How to fix

### Assessment

**Ready to commit?** [Yes/No/With fixes]
**Reasoning:** [1-2 sentences]
```

## Common Mistakes

| Mistake | Fix |
|---------|-----|
| Reviewing files outside diff | Only review what changed |
| Flagging pre-existing issues | If it was there before the diff, ignore it |
| Style nitpicks as "Critical" | Reserve Critical for actual bugs/security |
| No file:line references | Always cite specific locations |
| Vague "improve X" feedback | Be specific about what and why |
