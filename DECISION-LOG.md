# Decision log

## 001. Persist the API Data Protection key ring in PostgreSQL

- **Date:** 2026-12-18
- **Status:** Accepted
- **Related:** [Issue #539](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/issues/539), [implementation PR #540](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/pull/540)

### Context and decision

The Render API deployment has no persistent disk. When a restart or redeploy removed the filesystem key ring, the API could no longer decrypt previously saved document passwords. Budget report generation could therefore fail even with document storage disabled: the report still needs the user's password to protect the PDF before delivery.

Use `DataProtection:KeyStore=Database` on deployments without a persistent disk. The default `FileSystem` mode remains available for deployments that deliberately use a durable `DataProtection:KeyPath`. Document retention flags govern whether files are saved, not whether document passwords are required or generated reports are password-protected. No Web or Mobile configuration changes are needed.

### How it works

1. ASP.NET Core generates and rotates Data Protection keys. In database mode it encrypts the key material using the certificate's public key and persists the key ring in PostgreSQL at `security."DataProtectionKeys"`. The API uses its existing `ConnectionStrings:DefaultConnection`; its startup migrations create the table. No key needs to be inserted manually.
2. Render supplies the password-protected PFX, encoded as Base64, and its export password. The API loads the certificate's private key in memory to unlock the key ring. The private key is not stored in PostgreSQL; neither the PFX nor the key ring requires a file on the server.
3. Data Protection unlocks each user's saved document password. The document password, not the PFX password, is used to protect the PDF. The user-facing document workflow is unchanged.

A configuration value containing a raw Data Protection key was not chosen: the database-backed ring retains previous keys and lets ASP.NET Core handle key generation and rotation. The PFX is a separate credential, backed up separately from the database.

### Set up the Render API

1. **Before switching an existing deployment**, check whether the old filesystem ring is needed and still recoverable. Preserve it before restarting and plan the migration separately. Database mode does not import filesystem keys automatically.
2. On a trusted Windows machine, generate a password-protected PFX once per environment. In **Windows PowerShell**:

   ```powershell
   $pfx = Join-Path $HOME 'zakainsights-keyring.pfx'
   if (Test-Path -LiteralPath $pfx) { throw "PFX already exists: $pfx. Reuse it for the existing deployment." }
   $password = Read-Host 'Choose a strong PFX export password' -AsSecureString
   if ($password.Length -eq 0) { throw 'The export password must not be empty.' }
   $cert = New-SelfSignedCertificate -Type Custom -Subject 'CN=ZakaInsights Data Protection' -CertStoreLocation 'Cert:\CurrentUser\My' -KeyAlgorithm RSA -KeyLength 3072 -KeyUsage KeyEncipherment,DataEncipherment -HashAlgorithm SHA256 -KeyExportPolicy Exportable -NotAfter (Get-Date).AddYears(10) -ErrorAction Stop
   Export-PfxCertificate -Cert $cert -FilePath $pfx -Password $password -CryptoAlgorithmOption AES256_SHA256 -NoClobber -ErrorAction Stop | Out-Null
   [Convert]::ToBase64String([IO.File]::ReadAllBytes($pfx)) | Set-Clipboard
   ```

   The PFX must include an RSA private key of at least 2048 bits; the example uses 3072. Save the export password in a password manager and back up the PFX securely outside Render. Base64 is not encryption; do not commit, log, or share either secret. Clear the clipboard after pasting the Base64 value.

3. In [Render → ZakaInsights API service → Environment](https://render.com/docs/configure-environment-variables), set these together on the **API service only**:

   | Variable | Value |
   | --- | --- |
   | `DataProtection__KeyStore` | `Database` |
   | `DataProtection__KeyEncryptionCertificateBase64` | The Base64 value copied from the full PFX, on one line |
   | `DataProtection__KeyEncryptionCertificatePassword` | The PFX export password, not an app login or document password |

4. Deploy an API build that includes #540 and has access to the existing PostgreSQL database. Use **Save only** if staging the variables for the next deployment. **Save and deploy** redeploys the existing build; it does not pick up the new code. Database mode rejects missing or invalid certificate configuration rather than silently switching stores.

### Verify and recover

- **Verify the cutover:** Check that the intended API build started, its migration completed, and the key ring has entries after exercising Data Protection. With a test account, set a document password and generate a report with document retention off. Open the downloaded PDF with that password. Restart the API, generate and open another report without changing the saved password, and confirm neither report was archived. Test any user password carried over from the old deployment separately; a successful new-password test does not prove the old keys were migrated.
- **Back up and restore:** Keep the database key-ring records and the matching PFX and export password. Reuse those credentials across restarts and redeploys; do not regenerate the certificate to fix a failed startup. ASP.NET Core rotates its own keys automatically. Certificate replacement is a separate migration: existing key entries still need the certificate that encrypted them, and the current configuration loads one certificate. Do not delete old keys or switch back to filesystem storage without planning for data protected by the database ring.
- **If an old key is missing:** Restore the original key ring from a backup if one exists. A new ring cannot decrypt a document password protected by a lost key. The current password-change flow reads the old saved password before validating the OTP, so receiving an OTP does not prove that reset will complete. Recovery for affected accounts is separate from this decision; do not delete archived files or assume they have been re-encrypted.
