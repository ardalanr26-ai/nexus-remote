# Virtual display driver (Phase 5) — not started

A real **extended** Windows desktop needs an *Indirect Display Driver* (IddCx, UMDF 2, C++). Screen capture
alone is mirroring, which this project will not label as an extended monitor.

Requirements (cannot be bypassed):
1. Visual Studio + Windows Driver Kit; start from Microsoft's `IndirectDisplay` sample.
2. Development: Windows *test-signing mode* (`bcdedit /set testsigning on`, reboot, watermark shown).
3. Distribution: an EV code-signing certificate and Microsoft Partner Center attestation signing.
4. Pipeline: driver swap-chain frames → GPU H.264 encode (Media Foundation / NVENC) → stream to the phone.
Until a signed driver ships, the Second Screen module will offer only clearly-labelled mirroring of an existing display.
