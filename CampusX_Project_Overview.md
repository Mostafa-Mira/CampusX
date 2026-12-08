# CampusX Project Overview

**DEPI Track — Fullstack.NET Web Development**

**Evidence snapshot — 8 December 2026, main `4d093e2`**

## Project summary

CampusX is a university-focused web marketplace for buying and selling study-related items. Students can list items they no longer use, find products by name, category, or price, and contact the seller from the listing. Administrators monitor accounts, listings, and reports. The project implements listing discovery and seller contact. Its promotion payment flow is simulated.

### Business problem and proposed solution

Students need books, notes, calculators, lab tools, and other supplies at suitable prices. Finding a used item or a buyer can take time when there is no dedicated marketplace. CampusX brings discovery, listing management, and seller contact into one place. University-email verification controls access, and moderation tools help administrators respond to inappropriate content. [SRS, §§1–3](Milestone-0/CampusX_SRS.docx) · [BRD, §§1–5](Milestone-0/CampusX_BRD.docx)

### Target users

| User | Primary activities |
| --- | --- |
| Student buyer | Browse or search for study essentials, view product and seller information, contact sellers, and submit reports. |
| Student seller | Create and manage their own listings, mark items sold, and optionally feature eligible listings through simulated promotion credits. Buyer and seller are activities within the same Student role. |
| Administrator | Monitor marketplace activity, manage student access, moderate listings, review reports, and manage Student/Admin roles. |

The SRS targets college students. The approved access policy verifies control of a mailbox on a participating university domain. Enrollment is outside the verification process. [Approved access policy](AGENTS.md) · [University registry](Milestone-3/Models/StudentUniversities.cs)

## Core features and implementation status

**Implemented** means a workflow is present in the reviewed source. **Partial** means some of the required workflow exists. **Pending** means additional implementation, approval, or release verification is needed. Prior local verification and hosted status are recorded separately below.

| Area | Status | Current scope |
| --- | --- | --- |
| Accounts and eligibility | Implemented | Email/password registration, sign-in and logout, Google sign-in and onboarding, explicit account linking, account recovery, and Set Password for eligible Google-linked accounts. Marketplace access requires university verification, subject to the local tester exception. |
| Marketplace discovery | Implemented | Responsive Home and product cards, name search, category and price filters, sorting by newest or price, and priority for active promotions. Available results exclude sold and removed listings. |
| Product details and contact | Implemented with limits | Listing details show image, price in EGP, description, status, and available seller information. Email and phone links are shown when data is present. The stored inquiry model has no complete user workflow. |
| Seller listing management | Partial | Add and edit listings, view My Products, and mark items sold. Owner hard deletion is Development-only and subject to relationship constraints. Production seller deletion remains pending. |
| Student profile | Partial | Profile data and update behavior exist in the model. A complete profile-editing workflow remains pending. |
| Reporting and moderation | Implemented | Students can report a listing or seller from Product Details. Admins can review product and user reports and mark them Reviewed. Separate Admin actions block accounts or soft-remove listings. Review alone changes only report status. |
| Admin Dashboard | Implemented | Overview and marketplace health, searchable and paginated directories, account details and block/unblock, product review and soft removal, report review, and guarded Student/Admin role changes. |
| Promotions and commission | Implemented as simulation | Students can simulate purchasing promotion credits and use them on their own eligible listings. Active promotions influence ordering. Commission is calculated and disclosed. Real payment and commission collection remain outside the implemented workflow. |

The approved green Direction 2 is visible in the responsive layout, centered search, sidebar, campus hero, EGP pricing, contained product images, and light and dark themes. Favorites and university/condition filters remain placeholders. Full UI acceptance remains open. [SRS, §§2–5](Milestone-0/CampusX_SRS.docx) · [Feature and verification record](STATE.md) · [MVC workflow guide](Milestone-3/README.md)

The SRS calls for responsive actions and search, secure password storage and access control, simple interaction, consistent data, browser and screen-size compatibility, and maintainable code. Performance targets and an exact browser matrix are unspecified. [SRS, §4](Milestone-0/CampusX_SRS.docx)

## System architecture and technology stack

`Razor view → MVC controller → business logic (BL) → repository interface → repository implementation → EF Core DbContext → SQL Server`

| Component | Responsibility |
| --- | --- |
| Razor views and ViewModels | Render forms, catalog and dashboard pages, and reusable components. Use HTML, CSS, and JavaScript for responsive interactions and themes. |
| MVC controllers | Handle HTTP requests, form validation, authorization entry points, ViewModels, and redirects. Account, marketplace, products, reports, Admin, and revenue have dedicated controllers or actions. |
| Business logic | Apply marketplace visibility, ownership, state changes, moderation, and revenue rules. Product and Category BL use repository interfaces. Identity and selected security, reporting, dashboard, and revenue operations retain framework services or direct EF access within their service or BL boundaries. |
| Repositories and EF Core | Run SQL queries and persist changes. Product and Category repositories share the request-scoped `CampusXDbContext`, so a new category and its listing can be saved atomically. Admin student and role management and report reads also use repositories. |
| Startup and security services | Configure dependency injection, Identity, cookie authentication, optional Google OAuth, policy handlers, protected product media, and environment-specific database startup. |

The stack includes C#, .NET 8, ASP.NET Core MVC, Razor, HTML/CSS/JavaScript, AutoMapper, ASP.NET Core Identity and Data Protection, EF Core 8.0.4, and Microsoft SQL Server. The repository includes a Visual Studio solution and launch profiles. The early collaboration record identifies GitHub for source control, Trello for task management, and Discord for meetings. [Project file](Milestone-3/CampusX.csproj) · [Startup](Milestone-3/Program.cs) · [Dependency injection](Milestone-3/Services/CampusXServiceCollectionExtensions.cs) · [Milestone collaboration record](Milestone-0/Screenshot%202026-09-08%20123957.png)

## Authentication and authorization

- **Identity:** GUID-based ASP.NET Core Identity users use cookie sessions. Login email and university email are separate. Google sign-in uses a persisted provider identity. Linking to an existing account requires authenticated ownership, explicit confirmation, and password confirmation. Email matching alone cannot link accounts.
- **University verification:** Registration or onboarding requires a matching university selection and exact email domain. An eight-digit OTP is sent to the university mailbox. It expires after 10 minutes and is single-use, with a 60-second resend cooldown and persisted send and attempt limits. Changing the university address revokes the previous confirmation.
- **Account recovery:** Identity reset links require approved mailbox proof. When eligibility for recovery comes from a different verified university address, the workflow requires proof from both inboxes. Eligible Google-linked accounts without a local password can set one using a fresh challenge to their already-verified university email. Legacy accounts without either approved recovery factor need a separate ownership-verification decision.
- **Authorization:** Default and fallback policies protect marketplace pages, including direct requests. Guests are sent to Login, unverified accounts to onboarding, and blocked accounts are denied. Role and eligibility are checked against current SQL state. Seller mutations check persisted ownership, and Admin actions require the eligible Admin role. State-changing forms use antiforgery protection. A private allowlisted Student tester exception is restricted to approved local Development environments.

| University | Exact domains enabled |
| --- | --- |
| Cairo University | `stud.cu.edu.eg` |
| Ain Shams University | `eng.asu.edu.eg`, `med.asu.edu.eg` |
| Helwan University | `pem.helwan.edu.eg` |

Alexandria University and unlisted domains remain unsupported. Personal email or a Google session alone provides no marketplace eligibility. [University registry](Milestone-3/Models/StudentUniversities.cs) · [Authorization evaluator](Milestone-3/Services/MarketplaceAccessEvaluator.cs) · [Recovery and setup](Milestone-3/README.md)

## Database and entities

| Entities | Data and relationships |
| --- | --- |
| `ApplicationUser` and Identity records | A GUID account can own many listings. The user holds Student/Admin role, blocking and university verification fields, and profile data. Identity stores user claims, external logins, and tokens. The application uses its role enum as the role source. |
| `Category` and `Product` | Each listing has one seller and one category. It stores listing details, price, image reference, availability, and a soft-removal flag. Sellers and categories can have many listings. |
| `Report` | Each report has a reporter and exactly one target, either a product or a user. Current statuses are Pending and Reviewed. |
| `ContactInquiry` | Links a buyer to a product. The entity and BL exist, while the stored inquiry workflow remains incomplete. |
| `PromotionCreditPurchase` and `ProductPromotion` | Store simulated credit purchases linked to a buyer and time-bounded promotions linked to a product. |
| `UniversityEmailVerification` and `UniversityVerificationAttempt` | Store account-linked verification challenges and attempts. The account also retains the exact verified email binding. |

The repository contains seven EF migrations covering the initial schema, corrections and product fields, revenue, Identity, and university verification. The conceptual class documents were reviewed separately. Their `UserAccount`, `StudentProfile`, and service classes describe the design at the time. The database entities and relationships above follow the current EF model. The SRS leaves several profile, contact, and reporting details open, and an approved repository-accessible class specification is still unavailable. [EF model](Milestone-3/Data/DbContexts/CampusXDbContext.cs) · [Entity mappings](Milestone-3/Data/Configurations/) · [Migration history](Milestone-3/Data/Migrations/)

## External services and integrations

| Integration | Intended use and verification |
| --- | --- |
| Gmail SMTP | STARTTLS on port 587 for university verification, password setup challenges, and account recovery. Earlier local university mailbox delivery was confirmed. Hosted delivery remains unverified. |
| Google OAuth | Optional external sign-in and explicit linking through Identity. The local callback is `https://localhost:7148/signin-google`. Earlier real local signup and repeat sign-in were confirmed. Hosted OAuth and real linking acceptance remain unverified. |
| MonsterASP.NET shared SQL Server | Shared database target for coordinated team development. The code guards shared startup and supports approved local Team Test access. The live schema and hosted integration remain unverified. |
| Simulated payment provider | Development payment simulation for promotion packages. No external payment gateway is wired into the flow. |

[Integration setup](Milestone-3/README.md) · [Verification record](STATE.md)

## Development milestones and slide-ready roadmap

The numbered entries below use the repository's milestone folders. Stages within Milestone 3 are grouped by deliverable for the roadmap.

| Stage | What to show on the slide | Evidence and status |
| --- | --- | --- |
| **1 · Requirements** | Define the student marketplace | **Milestone 0** · SRS and BRD document the problem, users, and core workflows. |
| **2 · UX design** | Establish the green CampusX design | **Milestone 1** · Direction 2 foundations and screen references are checked in. Full implemented UI acceptance remains open. |
| **3 · Marketplace build** | Find listings, contact sellers, and mark items sold | **Milestone 3** · MVC marketplace, SQL schema, search, owner workflows, and repository alignment are implemented. Production seller deletion and full profile editing remain pending. |
| **4 · Identity and access** | Verify university mailboxes and secure access | **Milestone 3** · Identity, Google, recovery, three-university OTP, Student/Admin policies, and owner checks are implemented with recorded local verification. |
| **5 · Administration and promotions** | Moderate listings and simulate featured placement | **Milestone 3** · Admin dashboard, moderation, reporting, role management, and simulated revenue are implemented with recorded local checks. |
| **6 · Release readiness** | Rehearse SQL upgrades and verify hosted workflows | **Pending** · Shared schema baseline, backup/restore rehearsal, and hosted authentication, email, and media acceptance. |

No Milestone 2 artifact is present in the reviewed repository. Dates and local check details are recorded in [STATE.md](STATE.md).

## Deployment strategy and verification

1. **Develop and verify locally.** Use Visual Studio or the documented .NET project setup and isolated SQL Server. The documented local runs cover marketplace, Admin, and authorization workflows. The latest university-domain tests used isolated SQL and mocked SMTP. Earlier real local Gmail and Google results are separate evidence.
2. **Prepare the shared database.** Confirm the actual migration history, back up existing data, preflight legacy users and relationships, and rehearse on a restored isolated copy. The last reported shared baseline ended at `20261110065800_AddRevenueSystem`. Verify whether `20261119142222_IdentityFoundation` and `20261119182114_AddUniversityEmailVerification` are still pending. The checked-in SQL review script stops at Revenue. Verify SQL application-lock support before the approved migration rollout.
3. **Configure hosting privately.** Set `DatabaseStartup:UseSharedDatabase=true` for shared SQL to suppress startup migrations and seeders. Configure HTTPS, the hosted Google callback, Gmail SMTP, the approved HTTPS recovery origin, persistent protected Data Protection keys, and persistent uploads served through authorized requests.
4. **Verify release acceptance.** Coordinate and verify the approved schema upgrade separately. Check onboarding, Google and password sign-in, recovery, permissions, media, listings, and Admin workflows on the actual deployment. Keep Team Test off public/Production hosting. The shared Team Test profile is for local Development with per-machine private opt-in, loopback HTTPS and client certificate, an explicit Student allowlist, and pinned certificate-validated SQL settings.

Live deployment and full acceptance have not been verified. This overview used document and source inspection and existing verification records. No tests or database checks were executed for it. [Deployment safeguards](AGENTS.md) · [Setup and shared SQL guidance](Milestone-3/README.md) · [Recorded results and blockers](STATE.md)

## Project deliverables

| Deliverable | Available artifact |
| --- | --- |
| Requirements and business scope | [CampusX SRS](Milestone-0/CampusX_SRS.docx) and [CampusX BRD](Milestone-0/CampusX_BRD.docx) |
| Visual design | [Green Direction 2 foundations and screens](Milestone-1/CampusX-community-design-green.pdf) and [screen-only reference](Milestone-1/campus-green-ui-only.pdf) |
| Conceptual class design | External CampusX Class Diagram and Classes Specifications, including the reviewed Word version with a UML image. No approved copy is checked into this repository. |
| Application and database | [MVC solution](Milestone-3/CampusX.slnx), [project](Milestone-3/CampusX.csproj), and [EF migrations](Milestone-3/Data/Migrations/) |
| Setup, status, and handoff | [Application README](Milestone-3/README.md), [project state](STATE.md), [project instructions](AGENTS.md), and this overview |

## Future enhancements and open work

- **Current scope still open.** Complete production seller listing control and profile editing, clarify supported seller contact and public data, reconcile price and category rules, and complete hosted and final UI acceptance. Stored inquiries and placeholder features should be scoped separately before being presented as complete.
- **BRD future enhancements.** Real online payments, optional delivery or pickup coordination, seller ratings and reviews, notifications for messages or relevant products, and more advanced search and recommendations. These ideas require separate approval before implementation. [BRD, §11](Milestone-0/CampusX_BRD.docx) · [Current boundaries and open issues](STATE.md)
