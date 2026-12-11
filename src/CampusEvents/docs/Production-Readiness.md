# Production Readiness

## Operational controls

| Control ID | Owner | Check | Status |
| --- | --- | --- | --- |
| OPS-ACCOUNT | Application maintainer | Login and registration rate limiting | NOT VERIFIED |
| OPS-HTTP-LOG | Application/host operator | HTTP metadata and redaction | NOT VERIFIED |
| OPS-SQL | Deployment operator / DBA | Database principal separation | NOT VERIFIED |
| OPS-SECRETS | Host operator | Configuration and session protection | NOT VERIFIED |
| OPS-DATA | Data/privacy owner | Registration information and security events | NOT VERIFIED |
| OPS-SUPPLY | Release maintainer | Dependency audit and artifact checksum | NOT VERIFIED |
| OPS-RECOVERY | Backup operator | Isolated restore or recovery rehearsal | NOT VERIFIED |

## Configuration

| Configuration | Development source | Production source |
| --- | --- | --- |
| ConnectionStrings:DefaultConnection | User secrets | Protected hosting configuration |
| SeedAccounts | Development user secrets | Not deployed |
| ASPNETCORE_ENVIRONMENT | Local launch profile | Hosting configuration |
| Application time zone | Local application policy | Approved institutional policy |
| Authentication cookies | ASP.NET Core Identity | Protected HTTPS sessions |
| Data Protection keys | Local developer profile | Protected persistent storage |
| TLS and network access | Local development | Approved hosting infrastructure |

## Database privileges

| Authority | Responsibility |
| --- | --- |
| Application runtime principal | Required application queries and writes |
| Migration principal | Authorized database schema changes |
| SQL Server administrator | Database administration, backup and recovery |
| Identity/security authority | Privileged account governance |
| Data/privacy owner | Information access and retention decisions |

## Account security

The laboratory account POST budget is five requests per minute per
request path and remote IP address.

Identity retains its inherited lockoutOnFailure setting of false.

## HTTP logging

Only the HTTP method, path, response status and duration are recorded.

Headers, cookies, passwords, query strings and request bodies are excluded
from the HTTP logging field configuration.

Production log access and retention require approval.

## Data inventory

| Data | Purpose | Authorized audience |
| --- | --- | --- |
| User display name and email | Account identity and registration oversight | Account holder and authorized users |
| Role membership | Authorization | Authorized administrators |
| Event organizer ID | Event ownership | Authorized application components |
| Registration records | Event participation and capacity | Participant and authorized organizer |
| Security events | Operational review | Authorized security operators |
| SQL backups | Recovery | Authorized recovery operators |

## Session protection

Production cookies must use HTTPS and HttpOnly protection.

Persistent Data Protection key storage, key encryption, access and recovery
must be approved by the hosting operator.

## Application time policy

Status: BLOCKED—POLICY UNDECIDED

The approved application time zone and daylight-saving policy must be
confirmed before production deployment.

## Dependency audit

- SDK version: Pending
- Package versions: Pending
- Vulnerability findings: Pending
- Release checksum: Pending

## Release decision

Production host configuration, recovery targets, retention policy
and deployment approval remain pending.

## Lesson 10 - Hosting Configuration

- Hosting plan: MonsterASP.NET Free
- Runtime: .NET 10
- Database: Microsoft SQL Server
- Environment: Production
- Runtime database permissions: Read+Write
- Connection string: Protected environment variable
- HTTPS certificate: Pending activation
- Production account bootstrap: Pending verification