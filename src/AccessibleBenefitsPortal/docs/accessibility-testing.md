# Accessibility testing — JAWS and axe checklist

How pages like this sample are checked against **WCAG 2.1 AA / Section 508**.
This is the testing process I follow; automated tools catch only part of
the issues, so manual keyboard and screen-reader passes are always included.
(I do not claim an accessibility certification — this documents hands-on
testing practice.)

## 1. Automated checks (axe)

Run [axe DevTools](https://www.deque.com/axe/devtools/) (browser extension)
on each page and each page state:

- [ ] Initial page load — zero critical/serious violations.
- [ ] After a failed form submit (error summary visible).
- [ ] Confirmation page.
- [ ] Re-run after every markup change; treat new violations as build breaks.
- [ ] Check the "needs review" items manually (axe cannot judge label
      quality, heading meaning, or focus order).

Typical axe findings to fix at the source: missing form labels
(`label`), insufficient contrast (`color-contrast`), duplicate ids,
missing `lang`, landmarks not unique (`landmark-unique`).

## 2. Keyboard-only pass (no mouse)

- [ ] Tab from the top: first stop is the **skip link**; activating it moves
      focus to main content.
- [ ] Focus indicator is clearly visible on every interactive element
      (WCAG 2.4.7) and focus order matches visual order (2.4.3).
- [ ] Every control is reachable and operable: links (Enter), select
      (arrow keys), checkbox (Space), button (Enter/Space). No keyboard trap
      (2.1.2).
- [ ] Submit with errors: focus moves to the error summary; each summary
      link moves focus to its field.
- [ ] Page is usable at 200% zoom / 320px width without horizontal
      scrolling (1.4.4, 1.4.10).

## 3. JAWS screen-reader pass

Test with JAWS + Chrome (and spot-check NVDA/Firefox where available):

- [ ] Page title is announced and describes the page (2.4.2).
- [ ] Landmark navigation (JAWS `R` / `;` region keys): banner, navigation
      (labelled "Primary"), main, contentinfo are present and unique.
- [ ] Heading navigation (`H`): one `h1`, headings in logical order,
      error-summary heading appears after failed submit.
- [ ] Form fields (`F` / Tab): each announces its label, required state,
      hint text (`aria-describedby`), and — after an error — the error
      message.
- [ ] Error summary is announced on submit (`role="alert"` + focus move);
      summary links are understandable out of context.
- [ ] Lists, fieldset/legend grouping, and button names announce correctly.
- [ ] Nothing meaningful is conveyed by color alone (1.4.1); required
      fields are not marked by asterisk/color only.

## 4. Visual checks

- [ ] Text contrast ≥ 4.5:1 (≥ 3:1 for large text) — verify with axe or a
      contrast checker; placeholder text is never used as a label.
- [ ] Focus outline contrast ≥ 3:1 against adjacent colors (1.4.11).
- [ ] Content survives text-spacing overrides (1.4.12) and Windows
      forced-colors mode.

## Notes

- Server-side validation is authoritative: the form works with JavaScript
  disabled, and errors are rendered in HTML (not injected only by script).
- Fix order: semantic HTML first, ARIA only where native semantics are
  insufficient ("no ARIA is better than bad ARIA").
