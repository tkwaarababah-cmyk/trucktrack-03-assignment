# TruckTrack: Login and Register

Authentication feature for TruckTrack, a truck tracking system.
Built with Angular, ASP.NET Core 10 and PostgreSQL.

This project is based on our team repository (murad-shadeh/trucktrack-03),
which already included the login page, JWT authentication and route guards.

## My work
- Register (API and page). New accounts always get the Driver role.
- Forgot and reset password by email. The link works once and expires after 15 minutes.
- Login page links and a generic login error message.
- Matching design for the new authentication pages.

## Protected page
The driver pages (`/my-dashboard`, `/my-trips`) require a signed-in driver.
The API returns 401 without a token.

## Setup
1. In the API project, open Manage User Secrets and add:

```json
{
  "ConnectionStrings:DefaultConnection": "Host=localhost;Port=5432;Database=TruckTrackAuthDB;Username=postgres;Password=<password>",
  "Jwt:Key": "<long random key>",
  "Email": {
    "Host": "smtp.gmail.com",
    "Port": 465,
    "Username": "<email>",
    "Password": "<app password>",
    "FromAddress": "<email>",
    "FromName": "TruckTrack",
    "FrontendBaseUrl": "http://localhost:4200"
  }
}
```

2. Create the database (requires `dotnet-ef`):

```bash
cd backend
dotnet ef database update --project TruckTrack.Infra --startup-project TruckTrack.API
dotnet run --project TruckTrack.API --launch-profile https
```

3. Run the frontend:

```bash
cd frontend
npm install
ng serve -o
```