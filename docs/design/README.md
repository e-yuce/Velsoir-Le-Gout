# Gece · Design review

The [MVC home page](../screenshots/home.png) uses the colours of concept C. The [customer catalogue](../screenshots/menu.png) keeps search, price and guest minimums visible together. On the [phone layout](../screenshots/home-mobile.png), the header collapses and the search controls stack. The [shared stylesheet](../../Project/wwwroot/css/gece.css) defines the palette, focus indicators, typography and form controls. Razor partials share the same selection, allergen and order details across roles.

## Three concepts

Open [index.html](index.html) in a browser. The comparison and all three interactive screens work offline. In a preview, use the links at the bottom or the browser's Back button to return. Try searching, filtering by group size, opening a package, switching language and saving menus for comparison. Saved items last until you reload.

These are design studies outside the MVC app. They use a selection from the [sample catalogue](../../Project/Data/sample-data.json), including menu ratings, minimum guest counts and the default choices (including drinks). Turkish titles are editorial translations. Photos are illustrative. There is no account, availability check or checkout here.

| A · Sofra | B · Pazar | C · Gece |
| --- | --- | --- |
| ![Sofra: a featured table beside the search form](screens/sofra-1440.webp) | ![Pazar: filters above a compact grid](screens/pazar-1440.webp) | ![Gece: a featured dinner above a menu list](screens/gece-1440.webp) |
| [Tablet](screens/sofra-768.webp) · [Phone](screens/sofra-375.webp) | [Tablet](screens/pazar-768.webp) · [Phone](screens/pazar-375.webp) | [Tablet](screens/gece-768.webp) · [Phone](screens/gece-375.webp) |

## Browser checks

On 25 December 2026, a local Chrome review of the published MVC app covered all 35 full-page Razor views in 39 states at **375, 768 and 1440 CSS pixels**. The 117 screenshots included empty search and cart results, invalid and valid password reset links, and failed and successful payments. The images were reviewed in contact sheets with selected full-size checks. Only a selection appears in the repository.

- Across 108 checks (36 states × three widths), axe-core 4.14.1 reported no violations for the WCAG A/AA tags through 2.2. The browser checks also found no horizontal page overflow, broken images or clipped text in the sampled controls. The three additional states (rating, valid password reset and two-step login) had screenshot and overflow checks only.
- [Playwright tests](../../tests/Velsoir.Tests/BrowserTests.cs) cover the skip link, keyboard navigation, Escape returning focus, access to links without JavaScript, language switching, guest allocation, sign-in, payment retry, ratings and a partial refund at phone width.
- These checks leave parts of [WCAG 2.2 AA](https://www.w3.org/TR/WCAG22/) unverified, including screen-reader use and full keyboard journeys. Other browsers, physical devices, the configured map and a two-person call were outside this review.

### Mobile Lighthouse snapshot

| Page | Performance | Accessibility | Best practices | SEO |
| --- | ---: | ---: | ---: | ---: |
| Home `/` | 94 | 100 | 100 | 100 |
| Search `/Menu` | 100 | 100 | 100 | 100 |
| Package `/Menu/Details/11` | 100 | 100 | 100 | 100 |

Lighthouse 13.9.1, simulated mobile, local Release publish with seeded SQL Server data. Home was measured signed out. For the other pages, sign in as the demo customer and [preserve the session](https://github.com/GoogleChrome/lighthouse/blob/main/docs/authenticated-pages.md) during navigation. Verify the final URL to rule out measuring the login page. These are single-run lab scores and can vary. The package page initially scored 86: reserving the image space and collapsing mobile navigation before first paint removed the visible jump.

## Assets

WebP copies from [Unsplash](https://unsplash.com/license):
[brunch](https://images.unsplash.com/photo-1504754524776-8f4f37790ca0),
[cocktail](https://images.unsplash.com/photo-1551024709-8f23befc6f87),
[dinner](https://images.unsplash.com/photo-1414235077428-338989a2e8c0),
[family](https://images.unsplash.com/photo-1476224203421-9ac39bcb3327),
[gala](https://images.unsplash.com/photo-1558030006-450675393462),
[garden](https://images.unsplash.com/photo-1512621776951-a57141f2eefd),
[lunch](https://images.unsplash.com/photo-1490645935967-10de6ba17061),
[seafood](https://images.unsplash.com/photo-1467003909585-2f8a72700288),
[table](https://images.unsplash.com/photo-1504674900247-0877df9cc836),
[wedding](https://images.unsplash.com/photo-1511795409834-ef04bbd61622).

Local Latin and Latin Extended variable fonts via Fontsource: [DM Sans](https://fontsource.org/fonts/dm-sans) and [Newsreader](https://fontsource.org/fonts/newsreader). See the [DM Sans](fonts/dmsans-OFL.txt) and [Newsreader](fonts/newsreader-OFL.txt) licenses.
