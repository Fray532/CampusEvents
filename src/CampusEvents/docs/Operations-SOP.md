# Operations Standard Operating Procedure

| Stage | Operator action | Required handoff information |
| --- | --- | --- |
| Approve | Confirm change owner, reviewer, target and deployment window | Approval, release commit, artifact SHA-256 |
| Preflight | Confirm SQL target identity, migration state, protected configuration, service principal and recovery point | Configuration references, backup decision and recovery owner |
| Change | Apply reviewed migration with the deployment principal and promote the approved Release artifact | Ordered steps, command, environment and change record |
| Verify | Check startup, public catalog, Organizer and Participant workflows, role permissions and persisted records | Smoke-test outcomes, schema version and correlation IDs |
| Respond | If promotion fails, decide rollback, redeployment, recovery or escalation | Trigger, responsible operator, preserved evidence and communications |

## Release handoff

- Source commit: Pending
- GitHub Actions workflow: Pending
- Test results: Pending
- Artifact SHA-256: Pending
- Deployment environment: Pending
- Deployment approval: Pending

## Rollback

Stop promotion if a required build, test, migration or health check fails.

Use the previously approved compatible release when rollback is authorized.
Database recovery requires a separately approved recovery procedure.

## Lesson 10 - Deployment Procedure

1. Build and test the application.
2. Generate the EF Core migration script.
3. Apply the script to the hosted SQL Server database.
4. Configure the runtime database user.
5. Configure production environment variables.
6. Publish the application in Release configuration.
7. Create and upload the deployment ZIP.
8. Extract the application into wwwroot.
9. Restart the hosted application.
10. Verify the public website.