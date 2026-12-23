# The core has a BFF with an optional session store

- Date: 2026-12-18
- Status: Accepted
- Decided by: the owner
- Design: [Backend for frontend](../docs/bff.md)

## Context

A web app that keeps its tokens in the browser gives a script on the page access to those tokens. A backend for
frontend (BFF) keeps the tokens on the server and gives the browser one `HttpOnly` cookie. The endpoints hold no
domain rules, and applications use different identity providers.

## Decision

- `DTS.DDD.AspNetCore.Bff` holds the cookie, the refresh and the `Origin` check of a websocket.
- The package also holds the check against cross-site request forgery (CSRF). An example of CSRF is a form on another
  site that posts to the API with the cookie of the browser.
- `IBffTokenProvider` connects the identity provider and uses the terms of OpenID Connect.
  `DTS.DDD.Auth.Supabase.AspNetCore` implements `IBffTokenProvider` for Supabase Auth.
- The session store is optional. Without a store, the tokens are in an encrypted cookie.
- `DTS.DDD.AspNetCore.Bff.EntityFramework` keeps the sessions in a Postgres table. An application can register its own
  `IBffSessionStore`.
- The BFF ignores the cookie on a request with `Authorization: Bearer`, so a mobile app keeps its own tokens.

## Alternatives

- A BFF for Supabase Auth only. An application with another identity provider could not use such a BFF.
- The BFF in DTS Pro. The endpoints hold no domain rules, so the BFF fits the core.

## Consequences

- Only a session store supports a sign-out on every device and a list of devices.
- The web app and the API need the same site, because the cookie has `SameSite=Strict`.
- Every replica needs the same Data Protection keys.
