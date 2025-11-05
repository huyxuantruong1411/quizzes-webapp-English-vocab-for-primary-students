# Quizzes WebApp - English Vocab for Primary Students

## Overview
This is a vocabulary learning platform inspired by Quizlet, built with ASP.NET Core MVC 8, using a Database-First approach with Entity Framework Core and SQL Server. It supports role-based authentication for Admin (Coordinator), Teacher, and Student. No public registration—only Admin can create users. Features include class management, study sets with flashcards, adaptive learning modes (flashcard and test), and progress tracking with charts.

### Features
- **Admin Panel**: CRUD users (Teachers/Students), classes, assign teachers/students.
- **Teacher Panel**: Manage study sets and flashcards, view assigned classes, track student progress with Chart.js.
- **Student Panel**: View assigned study sets, learn in flashcard mode, take tests (multiple-choice/match), view personal progress.
- **Authentication**: Custom login with role-based access, force password change on first login.
- **Database**: SQL Server with tables for users, classes, study sets, flashcards, progress, mastery.
- **UI**: Bootstrap 5 for responsive design, jQuery for interactive elements, Chart.js for visualizations.

### Prerequisites
- .NET 8 SDK
- Visual Studio 2022 or later
- SQL Server Express (or full SQL Server)
- Packages: EntityFrameworkCore, BCrypt.Net-Next (install via NuGet)

### Setup
1. Clone the repo:
   ```
   git clone https://github.com/huyxuantruong1411/quizzes-webapp-English-vocab-for-primary-students.git
   cd quizzes-webapp-English-vocab-for-primary-students
   ```

2. Restore NuGet packages:
   ```
   dotnet restore
   ```

3. Setup Database:
   - Run `createdb.sql` in SQL Server Management Studio to create VocabularyDB.
   - Update connection string in `appsettings.json` if needed.
   - Run the app to seed initial data (Admin: admin@example.com / Admin123!).

4. Run the app:
   ```
   dotnet run
   ```
   Or open in Visual Studio and press F5.

### Usage
- Login as Admin: admin@example.com / Admin123!
- Create Teachers/Students, classes.
- Login as Teacher: Create study sets, view progress.
- Login as Student: Learn flashcards, take tests.

### Seed Data
- Admin, sample Teacher, Student, class, study set with flashcards.

### Contributing
Fork the repo, create a branch, commit changes, push, and open a PR.

### License
MIT License (see LICENSE file if added).
```