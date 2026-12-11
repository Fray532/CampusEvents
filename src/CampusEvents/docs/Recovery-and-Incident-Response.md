# Recovery and Incident Response

## Outage runbook

1. Check the application health and current release.
2. Review restricted application and error logs.
3. Confirm the database connection and target database identity.
4. Review the EF Core migration history.
5. Escalate database problems to the authorized DBA.
6. Identify the approved backup and recovery point.
7. Restore to a separate isolated database when authorized.
8. Verify Events, Registrations, Identity accounts, roles, Categories
   and migration history.
9. Confirm recovery before restoring normal service.

## Security incident playbook

Scenario: An Administrator unexpectedly grants itself Organizer access
and accesses a foreign Event registration roster.

1. Identify the suspicious action.
2. Preserve restricted security-event metadata.
3. Investigate the account and role changes.
4. Coordinate account and session containment with the security owner.
5. Review credential and key protection.
6. Escalate possible participant information exposure to the privacy owner.
7. Restore approved access and verify application behavior.
8. Document findings and necessary follow-up actions.

## Recovery targets

- Recovery Point Objective (RPO): Pending institutional approval.
- Recovery Time Objective (RTO): Pending institutional approval.
- Recovery owner: Authorized DBA or backup operator.

## Rehearsal

- Scenario: Pending
- Environment: Pending
- Observations: NOT EXECUTED
- Outcome: Pending

## Lesson 10 - Hosting Recovery

If the hosted application fails:

1. Review the hosting application logs.
2. Verify the database connection configuration.
3. Check the database migration history.
4. Restart the hosted application.
5. Redeploy the previously verified Release package if necessary.
6. Verify application functionality and database persistence.