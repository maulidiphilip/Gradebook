# Roles and security

## Who can do what

| Action | Admin | Teacher |
| --- | --- | --- |
| Enter marks | any class, any term | own class and subject, current term |
| See results | overall or by subject | own subject only |
| Download report cards | yes | no |
| Add, rename, move, remove students | yes | no |
| Add, remove teachers and assign classes | yes | no |
| Promote classes | yes | no |

One class and subject has exactly one teacher per school year.
The rules are enforced by the API (and tested), not only hidden in the screens.

## Protections
- Passwords are hashed by ASP.NET Core Identity; accounts lock after repeated failures.
- Sign-in is also rate limited per network address.
- Login cookie is HttpOnly and SameSite=Strict, and HTTPS-only in production.
- All database queries are parameterised by Entity Framework Core.
- Input lengths and ranges are checked by the API and by database constraints.
- Secrets live in environment variables or user secrets, never in the repository.

## Known limits
- No record yet of who changed which mark.
- The deployed app connects to PostgreSQL as its superuser; a restricted account would be safer.
- No two-factor sign-in.
