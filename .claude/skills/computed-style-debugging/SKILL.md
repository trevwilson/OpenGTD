---
name: computed-style-debugging
description: Use when matching CSS styling between two app versions, debugging layout differences, or when screenshot comparisons aren't revealing why layouts differ
---

# Computed Style Debugging

## Overview

Query computed CSS styles directly via browser devtools instead of screenshot-compare-guess-reload cycles. Compare exact property values between reference and target implementations.

## When to Use

- Matching styling between two app versions (migration, rewrite)
- Layout looks "off" but you can't pinpoint why
- Screenshot comparisons show differences but not causes
- Need pixel-perfect alignment between implementations

## Core Pattern

**Before (inefficient):**
```
screenshot → eyeball difference → guess CSS change → reload → repeat
```

**After (precise):**
```
query computed styles from both → compare values → fix exact discrepancies → verify
```

## Quick Reference

| Task | Script |
|------|--------|
| Get element styles | `getComputedStyle(el)` |
| Get specific props | `s.padding, s.width, s.marginTop` |
| Get bounding rect | `el.getBoundingClientRect()` |
| Measure gaps | `nextEl.top - prevEl.bottom` |

## Implementation

Use chrome-devtools MCP's `evaluate_script` to query styles from both versions:

```javascript
// Query multiple elements at once
() => {
  const getStyles = (selector, props) => {
    const el = document.querySelector(selector);
    if (!el) return { error: 'not found' };
    const s = getComputedStyle(el);
    const result = { selector };
    props.forEach(p => result[p] = s[p]);
    return result;
  };

  const props = ['width', 'padding', 'paddingLeft', 'paddingRight',
                 'paddingTop', 'paddingBottom', 'margin', 'marginTop',
                 'marginBottom', 'fontSize', 'lineHeight', 'height'];

  return {
    sidebar: getStyles('.sidebar', props),
    navItem: getStyles('.nav-item', props),
    navLink: getStyles('.nav-link', props),
  };
}
```

**Measuring gaps between elements:**
```javascript
() => {
  const items = Array.from(document.querySelectorAll('.nav-item'));
  const item1 = items.find(el => el.textContent.includes('Reference'));
  const item2 = items.find(el => el.textContent.includes('Weekly'));

  const rect1 = item1.getBoundingClientRect();
  const rect2 = item2.getBoundingClientRect();

  return {
    item1Bottom: rect1.bottom,
    item2Top: rect2.top,
    gap: rect2.top - rect1.bottom,
    item1PaddingBottom: getComputedStyle(item1).paddingBottom
  };
}
```

## Workflow

1. **Select reference page** (the "correct" version)
2. **Query computed styles** for relevant elements
3. **Select target page** (version being fixed)
4. **Query same styles** with same script
5. **Compare values** - exact discrepancies become obvious
6. **Fix CSS** to match reference values
7. **Re-query to verify** changes took effect

## Common Discoveries

| Symptom | Typical Cause |
|---------|---------------|
| Extra vertical gap | `:first-of-type`/`:last-of-type` hitting wrapper div |
| Wrong element width | Padding on wrong container level |
| Faded colors | Opacity stacking or wrong color variable |
| Text misaligned | Different line-height or padding values |

## Example: Finding Hidden Padding

Problem: Gap after "Reference" item was larger than reference version.

Query revealed:
```json
// Reference version
{ "paddingBottom": "4px" }

// Target version
{ "paddingBottom": "16px", "isLastOfType": true }
```

**Root cause:** Wrapper `<div>` made Reference `:last-of-type` within its container, triggering 1rem padding rule meant for actual last item.

**Fix:** Remove wrapper div so all items are siblings.

## When NOT to Use

- Visual design exploration (screenshots better for gestalt)
- Color/aesthetic judgments (need visual comparison)
- Animation debugging (need timeline tools)
- Single obvious CSS fix (just make the change)
