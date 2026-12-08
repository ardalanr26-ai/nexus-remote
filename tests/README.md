Unit tests live next to the code:
* C#: `windows/Nexus.Tests` (`dotnet test windows/Nexus.Tests`)
* Kotlin: `android/protocol/src/test` (`cd android && gradle :protocol:test`)
Both assert the same vectors in `protocol/test-vectors.json` (regenerate with `python3 protocol/test-vectors.py`).
