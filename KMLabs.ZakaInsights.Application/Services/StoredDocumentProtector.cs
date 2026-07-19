using System.Security.Cryptography;
using System.Text;
using KMLabs.ZakaInsights.Application.Interfaces;
using QuestPDF.Fluent;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    internal sealed class StoredDocumentProtector : IStoredDocumentProtector
    {
        private const string PdfContentType = "application/pdf";
        private const string CsvContentType = "text/csv";
        private const int PasswordIterations = 210_000;
        private const int SaltSize = 16;
        private const int NonceSize = 12;
        private const int TagSize = 16;
        private static readonly byte[] CsvHeader = "ZAKACSV1"u8.ToArray();

        /// <inheritdoc />
        public byte[] Protect(
            byte[] content,
            string contentType,
            string password,
            CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();
            return IsPdf(contentType)
                ? ProtectPdf(content, null, password, ct)
                : ProtectBinary(content, password);
        }

        /// <inheritdoc />
        public byte[] PrepareForDownload(
            byte[] content,
            string contentType,
            string password,
            CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();
            return IsPdf(contentType)
                ? content
                : UnprotectBinary(content, password);
        }

        /// <inheritdoc />
        public byte[] Reprotect(
            byte[] content,
            string contentType,
            string? currentPassword,
            string newPassword,
            CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();

            if (IsPdf(contentType))
            {
                return ProtectPdf(content, currentPassword, newPassword, ct);
            }

            var unprotected = currentPassword == null || !HasCsvHeader(content)
                ? content
                : UnprotectBinary(content, currentPassword);
            return ProtectBinary(unprotected, newPassword);
        }

        private static bool IsPdf(string contentType) =>
            string.Equals(contentType, PdfContentType, StringComparison.OrdinalIgnoreCase);

        private static byte[] ProtectPdf(
            byte[] content,
            string? currentPassword,
            string newPassword,
            CancellationToken ct)
        {
            var inputPath = Path.Combine(Path.GetTempPath(), $"zaka-upload-{Guid.NewGuid():N}.pdf");
            var outputPath = Path.Combine(Path.GetTempPath(), $"zaka-upload-{Guid.NewGuid():N}.pdf");

            try
            {
                File.WriteAllBytes(inputPath, content);
                ct.ThrowIfCancellationRequested();

                var operation = DocumentOperation.LoadFile(inputPath, currentPassword);
                if (currentPassword != null)
                {
                    operation = operation.Decrypt();
                }

                operation
                    .Encrypt(new DocumentOperation.Encryption256Bit
                    {
                        UserPassword = newPassword,
                        OwnerPassword = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)),
                        AllowPrinting = true,
                        AllowContentExtraction = false,
                        AllowAnnotation = false,
                        AllowAssembly = false,
                        AllowFillingForms = false,
                        EncryptMetadata = true
                    })
                    .Save(outputPath);
                ct.ThrowIfCancellationRequested();
                return File.ReadAllBytes(outputPath);
            }
            finally
            {
                if (File.Exists(inputPath))
                    File.Delete(inputPath);
                if (File.Exists(outputPath))
                    File.Delete(outputPath);
            }
        }

        private static byte[] ProtectBinary(byte[] content, string password)
        {
            var salt = RandomNumberGenerator.GetBytes(SaltSize);
            var nonce = RandomNumberGenerator.GetBytes(NonceSize);
            var tag = new byte[TagSize];
            var ciphertext = new byte[content.Length];
            var key = Rfc2898DeriveBytes.Pbkdf2(
                password,
                salt,
                PasswordIterations,
                HashAlgorithmName.SHA256,
                32);

            try
            {
                using var aes = new AesGcm(key, TagSize);
                aes.Encrypt(nonce, content, ciphertext, tag, CsvHeader);

                using var output = new MemoryStream(
                    CsvHeader.Length + SaltSize + NonceSize + TagSize + ciphertext.Length);
                output.Write(CsvHeader);
                output.Write(salt);
                output.Write(nonce);
                output.Write(tag);
                output.Write(ciphertext);
                return output.ToArray();
            }
            finally
            {
                CryptographicOperations.ZeroMemory(key);
            }
        }

        private static byte[] UnprotectBinary(byte[] content, string password)
        {
            if (!HasCsvHeader(content))
            {
                throw new InvalidOperationException(
                    "The stored document is not password protected. Reset the document password to secure existing uploads.");
            }

            var offset = CsvHeader.Length;
            var salt = content.AsSpan(offset, SaltSize);
            offset += SaltSize;
            var nonce = content.AsSpan(offset, NonceSize);
            offset += NonceSize;
            var tag = content.AsSpan(offset, TagSize);
            offset += TagSize;
            var ciphertext = content.AsSpan(offset);
            var plaintext = new byte[ciphertext.Length];
            var key = Rfc2898DeriveBytes.Pbkdf2(
                password,
                salt,
                PasswordIterations,
                HashAlgorithmName.SHA256,
                32);

            try
            {
                using var aes = new AesGcm(key, TagSize);
                aes.Decrypt(nonce, ciphertext, tag, plaintext, CsvHeader);
                return plaintext;
            }
            catch (AuthenticationTagMismatchException ex)
            {
                throw new InvalidOperationException(
                    "The stored document could not be opened with the configured document password.",
                    ex);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(key);
            }
        }

        private static bool HasCsvHeader(byte[] content) =>
            content.Length >= CsvHeader.Length + SaltSize + NonceSize + TagSize &&
            content.AsSpan(0, CsvHeader.Length).SequenceEqual(CsvHeader);
    }
}
