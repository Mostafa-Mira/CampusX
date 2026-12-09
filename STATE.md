# CampusX project state

**Last updated 2026-12-09 (Africa/Cairo).** Reviewed `main` at `49248e0` and the local readiness changes. CampusX uses ASP.NET Core MVC, .NET 8, Razor, EF Core 8.0.4, and SQL Server. The user reports an existing MonsterASP.NET deployment with working login and Stripe payments. The readiness changes await a separate hosted upgrade and publish.

Use [AGENTS.md](AGENTS.md) for approved scope and durable rules and the [MVC README](Milestone-3/README.md) for setup. Source paths below are relative to `Milestone-3/`.

## Implementation status

| Area | Current implementation | Verification and limits |
| --- | --- | --- |
| Registration, login, and logout | Identity password registration and sign-in, cookie sessions, antiforgery POSTs, logout, and local return URLs. Signup keeps login and university emails separate and starts university onboarding. `Controllers/AccountController.cs`, `Models/ApplicationUserBL.cs`, `ViewModel/SignUpViewModel.cs` | Locally exercised, including failed passwords, unverified onboarding, and logout. |
| University email verification | Gmail SMTP sends an eight-digit, single-use code. SQL persists cooldowns, send and attempt limits, expiry, and the confirmed-address binding. Changing the address revokes eligibility. Exact approved domains are enabled for Cairo, Ain Shams, and Helwan under the verified-mailbox ownership policy. Alexandria remains disabled. `Models/UniversityEmailVerificationBL.cs`, `Models/StudentUniversities.cs`, `Views/Account/PendingUniversityVerification.cshtml` | The user confirmed real inbox delivery and successful marketplace entry in an earlier local session. Shared/hosted SMTP delivery remains unverified. |
| Google sign-in and linking | Optional OAuth configuration, provider-key login, passwordless signup with university onboarding, collision handling, and explicit linking from an authenticated account with password confirmation. `Controllers/AccountController.Google.cs`, `Program.cs` | The user confirmed real local Google signup, denial before university verification, and sign-in again after logout. Existing-account linking is implemented. A hosted OAuth callback and live account-linking acceptance remain unverified. |
| Forgot/reset password | Generic queued requests, throttling, and an Identity reset link with a 30-minute protected ticket. An account needs a confirmed login email or verified university email. Where only a different university address is verified, recovery requires proof from both inboxes. Blocked accounts are excluded. `Controllers/AccountController.Recovery.cs`, `Models/PasswordRecoveryBL.cs`, `Services/PasswordRecoveryQueue.cs` | Accounts with neither recovery factor cannot self-recover. Live recovery inbox delivery and hosted HTTPS origin remain unverified. |
| Role and ownership authorization | `MarketplaceAccessEvaluator` reads current eligibility and role from SQL. Product Details uses the owner requirement, and ProductBL enforces persisted ownership on listing mutations. Admin removal has a separate policy. Promotions retain the transaction-bound ownership check in `RevenueBL`. | Local checks cover Student/Admin, blocked/unverified accounts, owner/non-owner actions, and antiforgery. |
| Home, details, and discovery | Name, category, price, seller university, and condition filters compose in the existing EF catalog query. Featured-first sorting remains in SQL. The university filter uses the approved registry and confirmed seller email binding. Home shares the category list between chips and sidebar. | Hosted acceptance for the new filters is pending. Product cards and Details continue to contain images. |
| Favorites | Eligible Students can save and unsave products at `/favorites`. A composite key permits one entry per user and product. Sold saved items remain labeled and removable. Deleted or moderated listings are hidden. | Requires the additive Favorites and condition migration before release. |
| Product management | Add/Edit persist optional condition and show it on cards and Details. Existing null conditions remain unspecified. Student owners can soft-delete in every environment. Admin lists, filtering, and moderation retain their existing path. | Seller deletion preserves listing relationships, reports, promotions, and saved-item references. |
| Student profile and communication | Account Settings allows eligible Students to update their existing full name. Product Details supports available seller email and phone links. | Other profile fields and broader contact channels remain open decisions. The stored inquiry backend has no exposed workflow. |
| Admin Dashboard | `/Admin` renders totals and Marketplace Health. `/Dashboard` redirects to `/Admin` after the Admin policy check. Administration links to Overview, Students, Products, and Reports. | Verified locally. |
| Reporting | Students can report products and other users from Product Details. Admins can filter and page reports at `/Admin/Reports`, inspect reasons and targets, and confirm Pending → Reviewed. `ReportBL` rechecks actors and uses `IReportRepository` for paged projections. | Tested on isolated local SQL. Reviewing preserves account and product states. Existing statuses and schema are retained. |
| Admin roles | `/Admin/Roles` provides searched, paginated account review and confirmed Student/Admin role changes through AdminRoleBL and IAdminRoleRepository. | Verified locally. Self-change and stale roles are rejected. Promotion requires university eligibility, and demotion preserves the last Admin under serialized transactions. |
| Admin Student Management | `/Admin/Students` supports search, filters, sorting, and SQL paging. `/Admin/Students/{id}` shows account details and listings, with confirmed Block and Unblock actions. The Admin policy protects reads and antiforgery-protected writes. `Controllers/AdminStudentsController.cs`, `Models/AdminStudentBL.cs`, `Models/ApplicationUserBL.cs`, `Data/Repositories/AdminStudentRepository.cs`. | Verified on isolated local SQL. Blocking controls account access and preserves verification, listings, and ownership. |
| Revenue and Payment Integration | Stripe-hosted Checkout for promotion credits, signature-validated fulfillment, owner promotions, featured ordering, and commission calculation/disclosure. Development simulation remains available under the existing rules. | The user reports working hosted Stripe payments. This pass preserves payment processing and hides purchase buttons if payment is unavailable. Hosted payment was not retested. |
| MonsterASP.NET shared SQL | The existing site uses shared hosting. The shared startup flag suppresses automatic migrations and both seeders. The new release requires a separately applied additive schema upgrade. | Current hosted migration history was not inspected. Use the [hosted upgrade sequence](Milestone-3/README.md#hosted-upgrade-for-favorites-and-condition). |
| Development Team Tester Access | Separate Student accounts enrolled through an Identity claim and console provisioning. The Team Test profile requires private opt-in and allowlist, approved SQL target, validated network SQL TLS, and loopback HTTPS with a per-machine client certificate. `Services/DevelopmentTesterAccess.cs`, `Data/Development/DevelopmentTesterProvisioner.cs`, `Properties/launchSettings.json` | Six temporary accounts provisioned and cleaned up in isolated local SQL. Tested certificate, loopback, allowlist, role, ownership, and Production denial. Shared enrollment was not verified. Confirm existing enrollment before approved provisioning. See [Team Test setup](Milestone-3/README.md#shared-team-tester-access). |

## Open issues and deployment work

1. **Shared SQL rollout.** Confirm the current hosted migration history. The expected baseline for this release is `20261119182114_AddUniversityEmailVerification`. Back up the database and apply the reviewed `20261209184144_AddProductConditionAndFavorites` upgrade before publishing. The checked-in `campusx_migrations_review.sql` ends at Revenue and predates this release.
2. **Hosting prerequisites.** Verify production HTTPS and Google callback registration, Gmail STARTTLS delivery, `PasswordRecovery:PublicOrigin`, and protected, persistent Data Protection keys. Password recovery throttling is per process. Confirm that uploads are persisted and served through authorized requests. External or separately hosted images are outside MVC authorization. Shared-test writes affect shared records, and direct SQL access is governed by SQL permissions. The legacy local details seeder has a fixed fixture password. Use the separate Identity provisioner for approved testers.
3. **Product rules and bugs.** The price ViewModel accepts 1–1,000,000 EGP, while BL and SQL permit zero. Add/Edit can create category records from submitted names. Price, taxonomy, and upload rules still need agreement. Ordinary concurrent edits can overwrite the same field. Ownership and deletion state are concurrency-checked. Category names lack a unique constraint, so concurrent first use can create duplicate categories.
4. **Decisions still open.** Identity retains the legacy-compatible one-character signup minimum. Agree on a password policy, recovery for legacy accounts with neither approved factor, seller data visibility, additional profile fields, and named team ownership. Full final UI approval and hosted acceptance of the new features remain open.

## Admin release boundaries

- Permanent account/product deletion through Admin management, editing another seller's product, restoring removed listings, and additional report statuses remain deferred.
- Before hosting, coordinate the shared migration baseline and backup separately. Verify SQL application-lock support, HTTPS, Gmail/Google settings, recovery PublicOrigin, persistent protected Data Protection keys, authorized/persistent uploads, and shared startup mode. Team Tester access remains restricted to authorized local Development environments.
## Verification record

- **2026-12-09, production readiness.** Audited marketplace, account, Revenue, reports, and Admin views and routes. Replaced the three marketplace placeholders with Favorites, verified-seller university, and condition. Linked the profile avatar to settings, added full-name editing and seller soft deletion, hid Alexandria's unsupported options and unconfigured purchase controls, and retained actionable verification states. Build passed with zero warnings and errors. Rehearsed the additive upgrade and idempotent rerun against isolated SQL seeded at the previous migration. Existing users, products, categories, reports, and promotion records were preserved. Production-mode Edge checks covered combined filters, featured ordering, Favorites concurrency and visibility, condition validation, ownership/antiforgery, profile editing, seller contact, Revenue availability, and the five Admin sections. Checked affected marketplace/profile layouts at 375, 768, and 1360 px in both themes. Live payments, hosted deployment, and hosted data were outside this verification.
- **2026-12-04, approved university-domain policy (Task 8B).** Enabled exact domains stud.cu.edu.eg (Cairo), eng.asu.edu.eg and med.asu.edu.eg (Ain Shams), and pem.helwan.edu.eg (Helwan). Eligibility proves mailbox ownership, not current student enrollment. Removed the Cairo numeric-local-part requirement. Matching university selection is checked in registration and OTP issuance/confirmation. Updated Admin verification projection and labels to reflect all enabled universities. Focused isolated-SQL tests passed OTP verification on all four domains, password login, synthetic Google-linked passwordless creation, pending-account changes, expiry/replay/wrong-code rejection, resend cooldown, mismatch/lookalike/personal/unlisted-domain rejection, blocked/unverified denial, existing Cairo access, and Admin/Student policy checks. Browser pages passed 375/1360 px light/dark checks. SMTP was mocked and real OAuth was not exercised. No schema change is required.
- **2026-12-04, university selection rollout.** StudentUniversities now distinguishes selectable entries from enabled verification support. Cairo, Ain Shams, and Helwan are selectable. Cairo's existing 14-ASCII-digit rule remains the only enabled rule. Official-source review did not establish another reliable student-only format, and the supplied Helwan page was inaccessible. Build passed with 0 warnings and 0 errors. Focused Edge/local SQL tests covered new selections, forged send requests, university/email mismatches, personal/lookalike addresses, preserved Cairo confirmation, blocked/unverified denial, and affected pages at 375/1360 px in both themes. No SMTP delivery, migrations, or shared database access occurred.
- **2026-12-04, final Admin review.** Build passed with 0 warnings and 0 errors. The focused Admin/IAM pass on isolated local SQL covered Tasks 1–7, current-session eligibility and role changes, direct GET/POST authorization, antiforgery, forged targets, non-owner mutations, concurrent blocking/removal/review/role changes, SQL totals, filters, and paging. Checked mobile/desktop light/dark pages and complete product images. The configured Identity/EF model matches the existing snapshot without a database connection. No migration is required for these Admin changes. Reviewed scoped DI, pending Git files, and credential/artifact patterns. Corrected the Roles navigation active marker. Dashboard aggregates, account blocking, and existing report mutations still use EF directly within BL; paginated reads and role/product persistence use scoped repositories. Deployment remains unverified.

- **2026-12-04, Admin Role Management.** Added searched/paged account review at `/Admin/Roles` with confirmed promote/demote POSTs. The BL rechecks actor eligibility, target role, self-change, and last-Admin protection under a transaction-owned SQL application lock. Build passed with 0 warnings and 0 errors. Isolated local SQL/Edge tests covered promotion/demotion, stale cookie permissions across Admin modules, stale submissions, self-change, invalid IDs/roles, antiforgery, blocked/unverified restrictions, account-data preservation, and concurrent cross-demotions. An isolated BL test verified the last-Admin guard prevents a write. Certificate-authenticated Team Testers were denied. Checked affected pages at 375 and 1360 px in both themes. Final integration and hosted acceptance remain pending.
- **2026-12-04, Admin UI integration.** Build passed with 0 warnings and 0 errors. Focused Edge suites on isolated local SQL under Production verified Overview → Students navigation, directory controls, account details, block/unblock and existing-session denial, product moderation, Student report submission, report review and target-management links. Totals, pagination, permission and antiforgery checks passed. Certificate-authenticated Team Testers were denied all Admin directories and mutation endpoints. Reviewed affected pages at 375 and 1360 px in both themes, with an additional 768 px Student/Overview check. Polished current-page navigation, breadcrumbs, mobile report labels, status badges, and dialog presentation. Hosted acceptance and the final security regression remain pending.
- **2026-12-04, Reports Management.** Build passed with 0 warnings and 0 errors. Focused Edge tests on isolated local SQL exercised product/user submission, reason validation, target validation, antiforgery, Admin-only reason/reporter visibility, status filters, pagination, repeated/concurrent review, and existing target-management links. Team Tester report reads/review were denied. Checked the affected pages at 375 and 1360 px in both themes. Baseline report methods and missing routes were inspected in source.
- **2026-12-04, Admin products.** Build passed with 0 warnings and 0 errors. Focused Edge tests on isolated SQL under Production checked Admin read/write authorization, search, status/category/seller filtering, sorting, pagination, invalid filters, antiforgery, soft removal, repeated and concurrent removal, and retained reports and promotions. A certificate-authenticated Team Tester was denied. Checked affected pages at 375 and 1360 px in both themes, image containment/fallback, and dialog focus/Escape. Baseline removal and visibility safeguards were inspected in source. No schema or shared database changes were made.
- **2026-12-04, Admin block/unblock.** Build passed with 0 warnings and 0 errors. Focused Edge tests on isolated local SQL verified existing-session revocation, authorization and antiforgery, current target role and self-target checks, concurrent and repeated POSTs, and preservation of university verification and listing data. Certificate-authenticated Team Tester POSTs were denied. Tested dialog focus and Escape at 375 and 1360 px in both themes.
- **2026-12-04, Admin Student Management.** Build passed with 0 warnings and 0 errors. Edge tests on isolated local SQL checked both Admin routes for all account eligibility cases, including a certificate-authenticated Development Team Tester. Tests covered filter submission, combined filters, sorting, paging both lists, invalid input and IDs, field privacy, removed-listing exclusion, and the existing dashboard, search and listing routes. The directory and details were checked at 375, 768, and 1360 px in both themes.
- **2026-12-04, Admin dashboard access.** Build passed with 0 warnings and 0 errors. Before the change, Edge confirmed anonymous access to `/Dashboard`. After the change, direct requests to both routes and their `/Index` variants honored the Admin policy in Development and Production against isolated local SQL. Cases covered guests, eligible and unverified Students and Admins, blocked sessions, a current-role change with an existing cookie, and a certificate-authenticated Development Team Tester. SQL totals and health percentages matched the view. Edge verified the navigation, keyboard focus, search, logout, and both themes at 375, 768, and 1360 px. No migrations or shared SQL access were used.
- **2026-11-26, startup refactor.** Build passed with 0 warnings and 0 errors. Before-and-after Edge tests on isolated local SQL matched for Student/Admin policies, owner-only CRUD, public CSS, protected product images, and Production HSTS. Post-refactor tests passed for mocked Google and email, recovery throttling, and certificate-protected Team Tester access. Startup probes replaced migration and seeding operations with markers. Local Development selected all three in order. Shared mode and Production skipped them.
- **2026-11-23, IAM and resource authorization:** The project built with 0 warnings and 0 errors. Baseline and final Edge checks on isolated local SQL matched for owner and non-owner Details actions, Edit, Delete, Mark Sold, Admin removal, and promotions. A concurrent seller change or moderation caused rollback, while Edit preserved a concurrent Sold status. Production policy, login/logout, mocked Google and university email flows, certificate-protected Team Tester access, responsive layouts, both themes, and complete product images passed. No migrations or shared database connections were used.
- **2026-11-23, repository interfaces:** Builds before and after alignment passed with 0 warnings and 0 errors. Isolated local SQL and Edge tests matched the baseline for marketplace reads, sorting and promotions, category creation, CRUD, ownership, concurrency, and rollback. Home still used one category query and one catalog query. Identity tests covered passwords and blocked accounts with mocked Google OAuth and email delivery. Team Tester startup and certificate-protected sign-in passed against the local catalog. Browser checks covered 375, 768, and 1360 px, light and dark themes, and full product images.
- **2026-11-22, repository verification:** `dotnet build Milestone-3/CampusX.csproj --no-restore` passed with 0 warnings and 0 errors. Edge tests on isolated local SQL passed catalog reads, filters, sorting, promotions, ownership, Add/Edit/Delete/Mark Sold, concurrent edits, and category rollback on an edit conflict. Home ran one category query and one catalog query. Marketplace layouts were checked at 375, 768, and 1360 px in light and dark modes. Add/Edit label associations were checked in the browser. Tests exercised Identity password sign-in, university verification with a mock mailbox, and sign-in through a mock Google OAuth provider. No migrations or shared database connections were used.
- **2026-11-20, documentation sync:** `dotnet build Milestone-3/CampusX.csproj --no-restore` passed with 0 warnings and 0 errors. Reviewed tracked sources, migration history in the repository, and documentation. This check used source inspection and a build.
- **2026-11-20, earlier local sessions:** The user confirmed real Gmail-to-university inbox delivery and real Google OAuth signup/sign-in. Local Edge and isolated SQL testing exercised Team Test provisioning and marketplace protections, including the app running under Production settings. A redacted configuration check confirmed the Team Test startup guard after updating remote SQL TLS settings, without contacting MonsterASP.NET.
- **Earlier local checks:** Simulated credits and promotion ordering, registration, and a valid 2 MB image upload were exercised. The repository contains no checked-in automated test suite. Local test evidence does not establish deployment or acceptance.
### Historical implementation notes for My Products and Mark Sold

**Status: Completed locally.** Built and manually verified in the browser against the shared database by the author.

**What it does**

- Adds a page at `/products/mine` listing the signed-in student's own products, both Available and Sold.
- Shows a header with counts ("N available · N sold"), then product cards using the existing `_ProductCard` partial with a status badge above each card.
- Cards have no separate Edit link. Editing, deleting, and marking as sold are done from the product's Details page ("View details").
- Empty state: a message and an "Add Product" button when the student has no listings.
- The sidebar "My Products" item in `_Layout` changed from a disabled "Soon" placeholder to a real link, highlighted when active.

**Files added**

| File | Purpose |
| --- | --- |
| `Controllers/MyProductsController.cs` | `GET /products/mine`. `[Authorize(Policy = MarketplaceAccessPolicies.Student)]`. Reads the student id from `ClaimTypes.NameIdentifier` only, never from the request. Calls `ProductBL.GetBySeller` and maps to `ProductCardViewModel`. |
| `ViewModel/MyProductsViewModel.cs` | `MyProductsViewModel` (item list, `AvailableCount`, `SoldCount`) and `MyProductItemViewModel` (card + `ProductStatus`). |
| `Views/MyProducts/Index.cshtml` | Page markup: heading and counts, `TempData` success messages, product grid, empty state. |

**Existing files changed (minimal)**

| File | Change |
| --- | --- |
| `Views/Shared/_Layout.cshtml` | Added `isMyProducts` flag; replaced the disabled My Products list item with a link to `MyProducts/Index`. |
| `Models/ProductBL.cs` | `GetBySeller` now includes `Category` so the category name appears on cards. |
| `wwwroot/css/campus-ui.css` | Appended `.my-product-item` rules at the end of the file. No existing rules changed. |

**Design decisions**

- Separate controller, so `ProductsController` (Add/Edit) was not modified and merge conflicts are avoided.

  ### Mark Product as Sold (added 2026-11-21)

**Status: Completed locally.** Built and manually verified in the browser against the shared database by the author.

**What it does**

- On a product's Details page, the seller sees a **Mark as Sold** button next to **Edit Product**. The button is shown only when the signed-in user is the product's seller, passes the Student policy, and the product status is `Available`.
- Clicking it shows a browser confirmation. On confirm, the product status changes to `Sold` and the user returns to the same Details page with the message "Product marked as sold."
- A sold product disappears from the public Home listing (Home already filters to `Available`) and remains visible to its seller in My Products with a "Sold" badge and updated counts.
- There is no UI to revert a product to Available.

**Files changed**

| File | Change |
| --- | --- |
| `Controllers/MyProductsController.cs` | Added `POST /products/mine/{id}/sold` (`MarkSold`). Student policy, `[ValidateAntiForgeryToken]`, seller id from the auth claim. Calls the existing `ProductBL.MarkSold`, which enforces ownership. `UnauthorizedAccessException` returns Forbid; `InvalidOperationException` and `DbUpdateConcurrencyException` return NotFound. Redirects to `Home/Details`. Added `using Microsoft.EntityFrameworkCore;`. |
| `Views/Home/Details.cshtml` | Added `@using CampusX.Enums` and a small form with a **Mark as Sold** button inside `product-details-actions`, after Edit Product and before Delete. Reuses existing button classes; no new CSS. |

**Design decisions**

- The action lives in `MyProductsController` (the author's own file) so `ProductsController` and `ProductsDeleteController` were not modified. The only shared file touched is `Details.cshtml`, with one additive block.
- No changes to `ProductBL`, models, migrations, or the database schema. `ProductBL.MarkSold` and `Product.ChangeStatus` already existed and are reused.
- Server-side ownership check: another student cannot mark someone else's product as sold even by posting directly.
- Mark as Sold is available in all environments. The December release also enables owner soft deletion in all environments.

**Known notes**

- Visual Studio may show TS2683 ("'this' implicitly has type 'any'") on the image `onerror` handler in `Details.cshtml`. This is an IntelliSense warning from the native TypeScript compiler on existing teammate code, not a build error, and it was not changed.
- Marking as sold is permanent from the UI. A "Mark as Available" action would need a new `ProductBL` method and endpoint.
- Edit is still allowed on sold products (existing behavior, not changed).

**Verification done**

1. Mark as Sold button appears on the seller's own available product Details page.
2. After confirming, status changes to Sold and the success message appears.
3. Product disappears from Home and remains in My Products with updated counts.

**Still worth checking**

- Another student's product Details page does not show the button.
- A direct POST to `/products/mine/{id}/sold` for another student's product is rejected (Forbid).
- Signed-out or non-student access is denied.
- Uses the existing `ProductBL` instead of direct `DbContext` access in the controller, following `AGENTS.md`.
- `_ProductCard`, Home, Revenue, Account, models, migrations, `DbContext`, and `Program.cs` were not changed. No schema or migration changes.
- Authorization is enforced server-side; hiding UI is a convenience only.
