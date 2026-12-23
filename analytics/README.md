## Private dashboard

Run node test.mjs from this directory with Node 24 to test the handler and SQL locally. The test adapts the D1 interface to SQLite. Check authentication on Workers separately.

For a separate deployment, create a D1 database, copy wrangler.json to wrangler.remote.json, set the database name and ID and apply schema.sql. Deploy with Wrangler using -c wrangler.remote.json. Set ADMIN_PASSWORD with wrangler secret put ADMIN_PASSWORD -c wrangler.remote.json using a unique random password. Sign in over HTTPS as admin. Keep credentials out of the client and repository. Forks should point MetricsUrl in Analytics.cs to their own service and update the consent text before distributing.

The public event endpoint accepts unverified reports. Totals are estimates. Monitor D1 quotas and rate limit the endpoint if needed.
