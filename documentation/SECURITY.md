# Security notes (Phase 1)
* Transport: TLS (self-signed RSA-2048, 10 years). Clients pin the SHA-256 fingerprint; system CA trust is not used.
* Pairing: 256-bit single-use secret in the QR, or 6-digit PIN. Proof is HMAC-SHA256 bound to both nonces, the
  device id and the TLS fingerprint (prevents relay/MITM). 5 failed attempts or 5 minutes ends the pairing window.
* Session auth: per-device 256-bit token; HMAC challenge-response on every connect (token never re-sent).
* Android: tokens stored in EncryptedSharedPreferences (Keystore-backed). Backups disabled.
* Windows: `devices.json`, `host.pfx` and `host.pw` live in `%LOCALAPPDATA%\NexusLink` (per-user ACL).
  **Known gap:** not yet DPAPI-encrypted — planned hardening.
* Frames are capped at 64 KiB; handshake has a 10 s timeout; unknown messages are rejected, never executed.
* The server listens on all interfaces (needed for LAN). It only accepts authenticated sessions, but you should
  allow it on **private** networks only (the installer's firewall rule does this).
* Not yet reviewed by a third party. Phase 7 includes a dedicated security review.
