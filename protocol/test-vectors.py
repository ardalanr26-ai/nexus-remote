#!/usr/bin/env python3
"""Generates protocol/test-vectors.json. C# and Kotlin tests must reproduce these values."""
import hmac, hashlib, json
def proof(key: bytes, label: str, server_nonce, client_nonce, fingerprint, device_id):
    msg = "|".join([label, server_nonce, client_nonce, fingerprint, device_id]).encode()
    return hmac.new(key, msg, hashlib.sha256).hexdigest()
v = {
  "fingerprint": "ab" * 32,
  "serverNonce": "c2VydmVyLW5vbmNlLTEyMzQ1Njc4",
  "clientNonce": "Y2xpZW50LW5vbmNlLTEyMzQ1Njc4",
  "deviceId": "device-0001",
  "pairSecretBase64Url": "c2VjcmV0LXNlY3JldC1zZWNyZXQtMTIzNDU2Nzg5MDEy",
  "pin": "123456",
  "token": "dG9rZW4tdG9rZW4tdG9rZW4tdG9rZW4tdG9rZW4tMDE",
}
import base64
def b64u(s): return base64.urlsafe_b64decode(s + "=" * (-len(s) % 4))
v["expected"] = {
  "pairProofSecret": proof(b64u(v["pairSecretBase64Url"]), "nexus-pair-v1", v["serverNonce"], v["clientNonce"], v["fingerprint"], v["deviceId"]),
  "pairProofPin": proof(v["pin"].encode(), "nexus-pair-v1", v["serverNonce"], v["clientNonce"], v["fingerprint"], v["deviceId"]),
  "authProof": proof(b64u(v["token"]), "nexus-auth-v1", v["serverNonce"], v["clientNonce"], v["fingerprint"], v["deviceId"]),
}
json.dump(v, open("protocol/test-vectors.json","w"), indent=2)
print(json.dumps(v["expected"], indent=2))
