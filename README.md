# TruckTrack: Login and Register

Authentication feature for TruckTrack, a truck tracking system.

## Technologies
Angular, ASP.NET Core 10, Entity Framework Core, PostgreSQL, JWT, BCrypt, smtp4dev.

## About this work
This project is based on our team repository (murad-shadeh/trucktrack-03),
which already included the login page, JWT authentication and route guards.

My additions:
- Register (API and page). New accounts always get the Driver role.
- Forgot and reset password by email. The link works once and expires after 15 minutes.
- Login page links, success messages and a generic login error message.
- Matching design for the new authentication pages.

## Protected page
`/my-trips` requires a signed-in driver, shows the user's name and has Logout.
The API returns 401 without a token.

## Configuration
In the API project, open Manage User Secrets and add:

```json
{
  "ConnectionStrings:DefaultConnection": "Host=localhost;Port=5432;Database=TruckTrackAuthDB;Username=postgres;Password=<password>",
  "Jwt:Key": "<long random key>"
}
```

Email setting names: `Email:Host`, `Email:Port`, `Email:Username`, `Email:Password`,
`Email:FromAddress`, `Email:FromName`, `Email:FrontendBaseUrl`.

## How to run

1. Start the local test inbox, then open http://localhost:5000:

```bash
dotnet tool install -g Rnwood.Smtp4dev
smtp4dev
```

2. Create the database and run the API (new terminal):

```bash
dotnet tool install -g dotnet-ef
cd backend
dotnet ef database update --project TruckTrack.Infra --startup-project TruckTrack.API
dotnet run --project TruckTrack.API --launch-profile https
```

3. Run the frontend (new terminal):

```bash
cd frontend
npm install
npx ng serve -o
```