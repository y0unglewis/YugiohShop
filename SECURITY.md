# Security

This is an educational desktop application, not a production payment system.

- Treat payment credentials committed in any previous revision as compromised. Replace/revoke them in the provider dashboard and review provider activity. Removing a credential from the current branch alone does not remove prior copies, caches or Git history.
- Current application code does not connect to a live payment provider. The optional local QR demonstration cannot transfer money.
- Configure SQL Server through the process environment variable `YUGIOHSHOP_CONNECTION_STRING`. Never commit real credentials or database backups.
- Existing passwords from the legacy version should be changed; successful legacy logins upgrade the stored password to PBKDF2. Back up and review the migration on a copy first.
- Report potential security issues privately to the repository owner; do not paste credentials or customer records into public issues.
