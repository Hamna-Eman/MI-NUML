# MI NUML - MI Room Management System

A web app for managing a university medical room (the MI Room): student visits, medicine stock, referral slips, reports and demand forecasting. Built with ASP.NET Core MVC, Entity Framework Core and SQL Server.


## Features

- **Student:** register with a NUML email and a 7-digit Student ID, edit the profile and picture, see visit history and referrals, print own referral slip.
- **Dispenser:** dashboard, search a student by ID, record a visit (stock is checked and reduced automatically), Quick Record for new students, view medicine stock.
- **Medical Officer:** everything above, plus observations, treatment and referrals on visits, medicine management, restock orders, referral slips, reports and **Medico AI**.
- **Medico AI:** forecasts next month's demand per medicine (Linear Regression + KNN), suggests restock orders and raises health and expiry alerts.
- **Reports:** visits per day, month or year. Click a bar to see the most dispensed medicines of that day, month or year.

## Tech Stack

ASP.NET Core MVC (.NET 10) · C# · Entity Framework Core 10 (Code First) · SQL Server Express · Razor views · custom CSS and JavaScript · cookie authentication with roles

## Getting Started

**Requirements:** .NET 10 SDK and SQL Server Express (`.\SQLEXPRESS`).

1. Clone the repository and open `MiNuml.sln`.
2. Check the connection string in `MiNuml/appsettings.json` and change the server name if needed.
3. Press **F5** in Visual Studio, or run `dotnet run --project MiNuml`.

The app creates the `MiNumlDb` database and adds sample data on the first run. To reset it, delete the database in SSMS and run the app again.

## Demo Accounts

Password for all accounts: `Demo@123`

| Role | Sign in with |
|---|---|
| Medical Officer | `mo@numl.edu.pk` |
| Dispenser | `dispenser@numl.edu.pk` |
| Student | `aman@numl.edu.pk` or Student ID `2258021` |

## Project Structure

```text
MiNuml/
├── Controllers/   Account, Dashboard, Medicines, Medico, Portal, Referrals, Reports, Students, Visits
├── Data/          AppDbContext and DbSeeder (sample data)
├── Models/        Entities and view models
├── Services/      Forecasting, health alerts, charts, working days
├── Views/         Razor views
└── wwwroot/       CSS, JavaScript, images
```
