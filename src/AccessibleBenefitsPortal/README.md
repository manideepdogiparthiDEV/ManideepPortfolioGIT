# AccessibleBenefitsPortal

ASP.NET Core Razor Pages benefits-application form built to **WCAG 2.1 AA /
Section 508** patterns (portfolio sample, fictional data, nothing is stored).

## Run

```bash
dotnet run --project src/AccessibleBenefitsPortal
# http://localhost:5001
```

Try submitting the empty form to see the accessible error summary.

## Accessibility features demonstrated

- Skip link to main content; `header` / labelled `nav` / `main` / `footer`
  landmarks; one `h1` per page, logical heading order.
- Visible labels programmatically associated with every control; hints and
  per-field errors linked via `aria-describedby`; required state exposed
  with `required` / `aria-required`, not color/asterisk alone.
- Server-side validation (works without JavaScript) with an error summary:
  `role="alert"`, focus moved to it by a small progressive-enhancement
  script, each error linking to its field.
- `fieldset`/`legend` grouping, autocomplete attributes, appropriate
  `type`/`inputmode` for email and numeric fields.
- Visible `:focus-visible` outline, full keyboard operability, contrast
  ratios documented in `wwwroot/css/site.css` (all ≥ 4.5:1 for text).

Testing process (axe automated checks + keyboard-only pass + JAWS pass) is
documented in [`docs/accessibility-testing.md`](docs/accessibility-testing.md).
