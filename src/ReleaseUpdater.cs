using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace NOXCrosshairPro
{
    internal static class ReleaseUpdater
    {
        internal const string AppFileName = "NOXCrosshairPro.exe";
        internal const string FeedFileName = "nox_update_url.txt";
        private const int ManifestLimit = 4096;
        private const int ExecutableLimit = 40 * 1024 * 1024;
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);

        private sealed class Release
        {
            public Version Version;
            public Uri Download;
            public string Sha256;
        }

        public static string FeedPath
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, FeedFileName); }
        }

        public static string ReadFeed()
        {
            if (!File.Exists(FeedPath)) return "";
            using (var stream = File.OpenRead(FeedPath))
                return Utf8.GetString(ReadLimited(stream, ManifestLimit)).Trim().TrimStart('\uFEFF');
        }

        public static Uri HttpsUri(string value)
        {
            Uri uri;
            if (!Uri.TryCreate(value, UriKind.Absolute, out uri) || uri.Scheme != Uri.UriSchemeHttps ||
                !string.IsNullOrEmpty(uri.UserInfo) || !string.IsNullOrEmpty(uri.Fragment))
                throw new InvalidDataException("Informe um endereço HTTPS válido para o canal.");
            return uri;
        }

        public static string Check(string target, string feed)
        {
            if (string.IsNullOrWhiteSpace(feed)) return "Canal de atualização ainda não configurado.";
            if (!IsUpdateTarget(target)) return "Use o nome " + AppFileName + " para atualizar.";

            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            Uri feedUri = HttpsUri(feed);
            byte[] manifest;
            using (var response = OpenHttps(feedUri))
            using (var stream = response.GetResponseStream())
                manifest = ReadLimited(stream, ManifestLimit);

            Release release = ParseRelease(manifest);
            if (release.Version <= CurrentVersion(target))
                return "Você já está na versão " + AppBranding.Version + ".";

            if (!IsStaged(target, release.Version))
            {
                string temp = target + ".download";
                try
                {
                    using (var response = OpenHttps(release.Download))
                    using (var stream = response.GetResponseStream())
                    using (var file = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
                        CopyLimited(stream, file, ExecutableLimit);

                    VerifyBinary(temp, release);
                    File.Copy(temp, target + ".pending.exe", true);
                    File.WriteAllBytes(target + ".pending.txt", manifest);
                }
                finally
                {
                    TryDelete(temp);
                }
            }
            return "Versão " + release.Version.ToString(2) + " pronta. Instala ao encerrar o programa.";
        }

        public static void StartPendingInstall(string target)
        {
            if (!IsUpdateTarget(target)) return;
            string helper = target + ".apply.exe";
            if (!File.Exists(target + ".pending.txt"))
            {
                TryDelete(helper);
                return;
            }

            try
            {
                ReadStaged(target);
                File.Copy(target, helper, true);
                using (Process parent = Process.GetCurrentProcess())
                using (var process = Process.Start(new ProcessStartInfo(helper,
                    "--apply-update " + parent.Id + " " + parent.StartTime.ToUniversalTime().Ticks)
                    { UseShellExecute = false, CreateNoWindow = true }))
                {
                    if (process == null) throw new IOException("O instalador não pôde ser iniciado.");
                }
            }
            catch (Exception ex)
            {
                ReportInstallError(target, ex);
            }
        }

        public static int InstallFromHelper(string helper, string[] args)
        {
            const string suffix = ".apply.exe";
            if (!helper.EndsWith(suffix, StringComparison.OrdinalIgnoreCase) || args.Length != 3) return 1;
            string target = helper.Substring(0, helper.Length - suffix.Length);
            int parentId;
            long parentStart;
            if (!IsUpdateTarget(target) || !int.TryParse(args[1], out parentId) ||
                !long.TryParse(args[2], out parentStart)) return 1;

            try
            {
                try
                {
                    using (Process parent = Process.GetProcessById(parentId))
                    {
                        if (parent.StartTime.ToUniversalTime().Ticks == parentStart && !parent.WaitForExit(20000))
                            throw new IOException("O programa ainda está aberto.");
                    }
                }
                catch (ArgumentException)
                {
                    // The original app has already exited.
                }

                ReadStaged(target);
                File.Replace(target + ".pending.exe", target, target + ".previous", false);
                TryDelete(target + ".pending.txt");
                TryDelete(target + ".update-error.txt");
                return 0;
            }
            catch (Exception ex)
            {
                ReportInstallError(target, ex);
                return 2;
            }
        }

        public static string InstallError(string target)
        {
            try
            {
                string path = target + ".update-error.txt";
                if (File.Exists(path))
                    using (var stream = File.OpenRead(path))
                        return Utf8.GetString(ReadLimited(stream, ManifestLimit));
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return "";
        }

        private static void ReportInstallError(string target, Exception ex)
        {
            try { File.WriteAllText(target + ".update-error.txt", ex.Message, Utf8); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private static bool IsUpdateTarget(string path)
        {
            return string.Equals(Path.GetFileName(path), AppFileName, StringComparison.OrdinalIgnoreCase);
        }

        private static Version CurrentVersion(string target)
        {
            FileVersionInfo info = FileVersionInfo.GetVersionInfo(target);
            return new Version(info.FileMajorPart, info.FileMinorPart);
        }

        private static bool IsStaged(string target, Version version)
        {
            if (!File.Exists(target + ".pending.txt")) return false;
            try { return ReadStaged(target).Version == version; }
            catch (IOException) { return false; }
            catch (InvalidDataException) { return false; }
            catch (CryptographicException) { return false; }
        }

        private static Release ReadStaged(string target)
        {
            Release pending;
            using (var manifest = File.OpenRead(target + ".pending.txt"))
                pending = ParseRelease(ReadLimited(manifest, ManifestLimit));
            if (pending.Version <= CurrentVersion(target))
                throw new InvalidDataException("A versão guardada já é antiga.");
            VerifyBinary(target + ".pending.exe", pending);
            return pending;
        }

        private static Release ParseRelease(byte[] bytes)
        {
            string[] lines = Utf8.GetString(bytes).TrimStart('\uFEFF').TrimEnd('\r', '\n').Replace("\r\n", "\n").Split('\n');
            Version version;
            if (lines.Length != 4 || !Version.TryParse(lines[0], out version) || version.Build != -1 ||
                !Regex.IsMatch(lines[2], @"\A[0-9a-f]{64}\z"))
                throw new InvalidDataException("O arquivo do canal de atualização está inválido.");

            byte[] signature;
            try { signature = Convert.FromBase64String(lines[3]); }
            catch (FormatException) { throw new InvalidDataException("A assinatura da versão está inválida."); }

            byte[] signed = Utf8.GetBytes(string.Join("\n", lines, 0, 3));
            using (var key = new RSACryptoServiceProvider(new CspParameters(24)))
            using (var resource = Assembly.GetExecutingAssembly().GetManifestResourceStream("NOXCrosshairPro.update-public.xml"))
            using (var reader = new StreamReader(resource, Utf8))
            {
                key.PersistKeyInCsp = false;
                key.FromXmlString(reader.ReadToEnd());
                if (!key.VerifyData(signed, CryptoConfig.MapNameToOID("SHA256"), signature))
                    throw new InvalidDataException("A assinatura da versão não foi reconhecida.");
            }
            return new Release { Version = version, Download = HttpsUri(lines[1]), Sha256 = lines[2] };
        }

        private static void VerifyBinary(string path, Release release)
        {
            using (var file = File.OpenRead(path))
            using (var sha = SHA256.Create())
            {
                if (file.Length == 0 || file.Length > ExecutableLimit)
                    throw new InvalidDataException("O tamanho do executável é inválido.");
                var hash = BitConverter.ToString(sha.ComputeHash(file)).Replace("-", "").ToLowerInvariant();
                if (hash != release.Sha256 || CurrentVersion(path) != release.Version)
                    throw new InvalidDataException("A versão ou o conteúdo do executável não confere.");
            }
        }

        private static HttpWebResponse OpenHttps(Uri uri)
        {
            for (int redirect = 0; redirect < 6; redirect++)
            {
                var request = (HttpWebRequest)WebRequest.Create(uri);
                request.AllowAutoRedirect = false;
                request.Timeout = 8000;
                request.ReadWriteTimeout = 8000;
                request.UserAgent = "NOXCrosshairPro/" + AppBranding.Version;
                request.CachePolicy = new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);
                var response = (HttpWebResponse)request.GetResponse();
                if (response.StatusCode == HttpStatusCode.OK) return response;

                using (response)
                {
                    int status = (int)response.StatusCode;
                    string location = response.Headers[HttpResponseHeader.Location];
                    if ((status != 301 && status != 302 && status != 303 && status != 307 && status != 308) ||
                        string.IsNullOrEmpty(location))
                        throw new IOException("O servidor não entregou o arquivo de atualização.");
                    uri = HttpsUri(new Uri(uri, location).AbsoluteUri);
                }
            }
            throw new IOException("O endereço de atualização redirecionou vezes demais.");
        }

        private static byte[] ReadLimited(Stream stream, int limit)
        {
            using (var output = new MemoryStream())
            {
                CopyLimited(stream, output, limit);
                return output.ToArray();
            }
        }

        private static void CopyLimited(Stream source, Stream destination, int limit)
        {
            byte[] buffer = new byte[16384];
            int count;
            int total = 0;
            while ((count = source.Read(buffer, 0, buffer.Length)) > 0)
            {
                total += count;
                if (total > limit) throw new InvalidDataException("O arquivo de atualização é maior que o permitido.");
                destination.Write(buffer, 0, count);
            }
        }

        private static void TryDelete(string path)
        {
            try { File.Delete(path); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}