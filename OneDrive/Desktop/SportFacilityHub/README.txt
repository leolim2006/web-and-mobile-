SPORT FACILITY HUB - ASP.NET Core MVC + EF Core + SQL Server Express
=====================================================================
Converted from the Python/tkinter "Facilities Hub" desktop app to a web
system for the AMIT2014 Web and Mobile Systems assignment.

WHAT THIS IS
------------
A from-scratch ASP.NET Core MVC rewrite. It reuses the *business logic* and
*data model* of your Python app (database.py's UserManager, FacilityManager,
BookingManager, MaintenanceManager, UsageManager, AuthManager,
StudentAuthManager) but every line of code is new C#/Razor - there is no
Python left anywhere. Two "sides" of the desktop app map to two areas here:

  Desktop app                          ->  Web app
  ------------------------------------------------------------------------
  main.py (staff/admin tkinter app)    ->  Admin area (HomeController,
                                            FacilitiesController,
                                            BookingsController,
                                            UsersController,
                                            MaintenanceController,
                                            UsageController), gated by
                                            AccountController's cookie login
  Separate StudentApp (student portal) ->  Student area (StudentController),
                                            gated by StudentAccountController
  theme.py / ThemeToggle widget        ->  wwwroot/css/site.css CSS
                                            variables + site.js toggle
                                            (instant swap, no rebuild,
                                            cookie-persisted)
  barcode_gen.py                       ->  QrCodeController (QRCoder NuGet
                                            package) - a phone-scannable QR
                                            code instead of a Code128 image,
                                            since it needs no native/system
                                            library on the server
  id_scanner.py webcam capture         ->  Browser getUserMedia + <canvas>
                                            in Student/Profile.cshtml,
                                            posted to
                                            StudentController.UploadProfilePicture
                                            (OCR auto-fill of card fields did
                                            NOT carry over - see LIMITATIONS)

PROJECT STRUCTURE
-----------------
SportFacilityHub.sln
SportFacilityHub/
  Models/          Entity classes (AppUser, Facility, Booking,
                   MaintenanceLog, UsageLog, Admin) - EF Core code-first,
                   data annotations only (no Fluent API), per the brief.
  Data/            ApplicationDbContext + DbInitializer (seed data)
  Services/        Business logic layer, one interface+class pair per
                   manager, ported from database.py
  ViewModels/      Form/view models with validation attributes
  Controllers/     One controller per module
  Views/           Razor views (Bootstrap 5 via CDN)
  wwwroot/         site.css, site.js, uploaded profile photos

SETUP (Visual Studio 2026)
---------------------------
1. Open SportFacilityHub.sln in Visual Studio 2026.
2. Let NuGet restore the packages listed in SportFacilityHub.csproj
   (Microsoft.EntityFrameworkCore.SqlServer, .Design, .Tools, QRCoder).
   If your installed SDK's EF Core tooling wants a different minor version,
   just update the package versions via the NuGet Package Manager - nothing
   else in the code depends on an exact version.
3. Make sure SQL Server Express (or LocalDB) is installed and running.
   Check/update the connection string in appsettings.json if your instance
   name isn't the default "localhost\SQLEXPRESS".
4. Open Tools > NuGet Package Manager > Package Manager Console and run:
       Add-Migration InitialCreate
       Update-Database
   (This is the migration step the brief asks you to demonstrate - it's
   left for you to run rather than pre-generated, the same way you'll do it
   for your own entity changes during development.)
5. Press F5 / Ctrl+F5 to run. The database is seeded automatically on first
   run (see Data/DbInitializer.cs) with sample facilities, users, and a
   default admin account.

LOGIN CREDENTIALS (for demonstration)
--------------------------------------
Staff/Admin login (at /Account/Login):
    Username: admin
    Password: admin123

Student portal login (at /StudentAccount/Login):
    Student ID: 23WMR12345   (seeded student "Leo Tan")
    Password:   <none set yet - type any password of 6+ characters on
                first login and it becomes that student's password from
                then on, exactly like the desktop app's account-claiming
                flow>

WHAT'S IMPLEMENTED
-------------------
Core modules:
  - Security: manual cookie authentication (NOT ASP.NET Core Identity),
    two independent schemes for staff vs. students
  - User Management: CRUD for Student/Faculty/Staff/Admin card records
  - Facility & Resource Management: CRUD, category (Room/Sports/Equipment),
    condition tracking
  - Room / Sports / Equipment Booking: one shared booking engine filtered
    by facility category, with time-slot conflict detection, approve /
    cancel / complete / reschedule workflow, expired-card blocking
  - Facility Usage & Maintenance Management: issue reporting (auto-flags
    facility as Under Maintenance), resolve workflow, check-in/check-out log
  - Student self-service portal: browse, book, view/cancel own bookings,
    change password, profile picture

Additional features (pick your favourites to write up in the report):
  - Light/dark theme toggle, instant + persisted (site.css/site.js)
  - QR code generation per user for facility check-in (QRCoder)
  - Webcam profile-photo capture (getUserMedia + canvas) as well as file
    upload, on the student Profile page
  - AJAX student-ID -> suggested email autofill (Users/Create)
  - AJAX "does this Student ID need first-time setup" hint on student login
  - Account-claiming login flow for students (no separate registration form)

LIMITATIONS / SUGGESTED NEXT STEPS
------------------------------------
- OCR/barcode scanning of a physical ID card (pytesseract/pyzbar in
  id_scanner.py) has no direct browser equivalent without a 3rd-party
  JS OCR/barcode-reading library; this was intentionally left out rather
  than half-implemented. If you want to chase the extra marks, look at
  a client-side barcode-reading library (e.g. one that uses the
  BarcodeDetector web API) to decode a card's barcode from the webcam
  feed captured in Student/Profile.cshtml.
- No email sending is wired up (e.g. for password reset) - the "Additional
  Features" list in the brief has several email-based ideas if you want to
  add one.
- Client-side validation works through jQuery Validation Unobtrusive
  (already wired via _ValidationScriptsPartial); double check it fires
  correctly for the DataAnnotations you add if you extend the models.
