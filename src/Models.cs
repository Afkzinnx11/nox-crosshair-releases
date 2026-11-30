using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace NOXCrosshairPro
{
    internal sealed class CrosshairProfile
    {
        public string Name;
        public int PresetIndex;
        public int ColorR;
        public int ColorG;
        public int ColorB;
        public int Opacity;
        public int ArmLength;
        public int Thickness;
        public int Gap;
        public bool CenterDot;
        public int CenterDotSize;
        public bool UseCustomDotColor;
        public int DotColorR;
        public int DotColorG;
        public int DotColorB;
        public bool Outline;
        public int OutlineThickness;
        public int OutlineOpacity;
        public int OutlineColorR;
        public int OutlineColorG;
        public int OutlineColorB;
        public bool GlowEnabled;
        public int RotationDeg;
        public bool SmoothAA;
        public string CustomImagePath;
        public int CustomImageScale;
        public int OffsetX;
        public int OffsetY;
        public int AdsMode;
        public bool FireExpand;
        public int FireExpandPx;

        public CrosshairProfile()
        {
            Name = "Novo Perfil";
            PresetIndex = 0;
            ColorR = 0;
            ColorG = 255;
            ColorB = 59;
            Opacity = 100;
            ArmLength = 7;
            Thickness = 2;
            Gap = 3;
            CenterDot = true;
            CenterDotSize = 2;
            UseCustomDotColor = false;
            DotColorR = 255;
            DotColorG = 45;
            DotColorB = 45;
            Outline = true;
            OutlineThickness = 1;
            OutlineOpacity = 90;
            OutlineColorR = 0;
            OutlineColorG = 0;
            OutlineColorB = 0;
            GlowEnabled = false;
            RotationDeg = 0;
            SmoothAA = false;
            CustomImagePath = "";
            CustomImageScale = 100;
            OffsetX = 0;
            OffsetY = 0;
            AdsMode = 0;
            FireExpand = false;
            FireExpandPx = 4;
        }

        public CrosshairProfile Clone(string newName)
        {
            CrosshairProfile copy = (CrosshairProfile)MemberwiseClone();
            copy.Name = string.IsNullOrEmpty(newName) ? Name : newName;
            return copy;
        }

        public Color GetColor()
        {
            return Color.FromArgb(255, Clamp(ColorR, 0, 255), Clamp(ColorG, 0, 255), Clamp(ColorB, 0, 255));
        }

        public void SetColor(Color c)
        {
            ColorR = c.R;
            ColorG = c.G;
            ColorB = c.B;
        }

        public string GetHexColor()
        {
            return FormatHex(ColorR, ColorG, ColorB);
        }

        public Color GetDotColor()
        {
            return Color.FromArgb(255, Clamp(DotColorR, 0, 255), Clamp(DotColorG, 0, 255), Clamp(DotColorB, 0, 255));
        }

        public void SetDotColor(Color c)
        {
            DotColorR = c.R;
            DotColorG = c.G;
            DotColorB = c.B;
        }

        public string GetDotHexColor()
        {
            return FormatHex(DotColorR, DotColorG, DotColorB);
        }

        public Color GetEffectiveDotColor()
        {
            return UseCustomDotColor ? GetDotColor() : GetColor();
        }

        public Color GetOutlineColor()
        {
            return Color.FromArgb(255, Clamp(OutlineColorR, 0, 255), Clamp(OutlineColorG, 0, 255), Clamp(OutlineColorB, 0, 255));
        }

        public void SetOutlineColor(Color c)
        {
            OutlineColorR = c.R;
            OutlineColorG = c.G;
            OutlineColorB = c.B;
        }

        public string GetOutlineHexColor()
        {
            return FormatHex(OutlineColorR, OutlineColorG, OutlineColorB);
        }

        private static string FormatHex(int r, int g, int b)
        {
            return string.Format("#{0:X2}{1:X2}{2:X2}", Clamp(r, 0, 255), Clamp(g, 0, 255), Clamp(b, 0, 255));
        }

        public void ClampAll()
        {
            if (string.IsNullOrEmpty(Name)) Name = "Perfil";
            Name = Name.Replace('\r', ' ').Replace('\n', ' ').Trim();
            if (Name.Length == 0) Name = "Perfil";

            PresetIndex = Clamp(PresetIndex, 0, CrosshairCatalog.PresetNames.Length - 1);
            ColorR = Clamp(ColorR, 0, 255);
            ColorG = Clamp(ColorG, 0, 255);
            ColorB = Clamp(ColorB, 0, 255);
            Opacity = Clamp(Opacity, 15, 100);
            ArmLength = Clamp(ArmLength, 2, 30);
            Thickness = Clamp(Thickness, 1, 6);
            Gap = Clamp(Gap, 0, 20);
            CenterDotSize = Clamp(CenterDotSize, 1, 8);
            DotColorR = Clamp(DotColorR, 0, 255);
            DotColorG = Clamp(DotColorG, 0, 255);
            DotColorB = Clamp(DotColorB, 0, 255);
            OutlineThickness = Clamp(OutlineThickness, 1, 3);
            OutlineOpacity = Clamp(OutlineOpacity, 20, 100);
            OutlineColorR = Clamp(OutlineColorR, 0, 255);
            OutlineColorG = Clamp(OutlineColorG, 0, 255);
            OutlineColorB = Clamp(OutlineColorB, 0, 255);
            RotationDeg = Clamp(RotationDeg, 0, 45);
            if (CustomImagePath == null) CustomImagePath = "";
            CustomImageScale = Clamp(CustomImageScale, 10, 200);
            OffsetX = Clamp(OffsetX, -200, 200);
            OffsetY = Clamp(OffsetY, -200, 200);
            AdsMode = Clamp(AdsMode, 0, 3);
            FireExpandPx = Clamp(FireExpandPx, 1, 12);
        }

        public static int Clamp(int value, int min, int max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
    }

    internal static class CrosshairCatalog
    {
        public static readonly string[] PresetNames = new string[]
        {
            "1. Cruz Fechada Fina",
            "2. Micro Cruz Fechada",
            "3. Cruz Aberta (CS / FPS)",
            "4. Cruz Aberta + Ponto",
            "5. Ponto Fino (Dot)",
            "6. Mira em T (Pro FPS)",
            "7. Círculo + Ponto (Holo)",
            "8. Chevron Tático (^)",
            "9. X Diagonal Tático",
            "10. Sniper Stadia (Long Range)",
            "11. Colchetes Táticos [ . ]",
            "12. Imagem PNG Personalizada"
        };

        public static readonly string[] AdsModes = new string[]
        {
            "Desligado (Sempre visível)",
            "Ocultar ao segurar Botão Direito",
            "Ocultar ao clicar (alternar Botão Direito)",
            "Trocar para Micro Ponto ao segurar Botão Direito"
        };

        public static readonly Color[] QuickPalette = new Color[]
        {
            Color.FromArgb(0, 255, 59),   // Verde Neon
            Color.FromArgb(0, 240, 255),  // Ciano
            Color.FromArgb(255, 45, 45),  // Vermelho
            Color.FromArgb(255, 255, 255),// Branco
            Color.FromArgb(255, 235, 0),  // Amarelo
            Color.FromArgb(255, 60, 200), // Rosa
            Color.FromArgb(255, 138, 0),  // Laranja
            Color.FromArgb(175, 95, 255)  // Roxo
        };
    }

    internal static class CrosshairShareCode
    {
        public const string Prefix = "NOX-";
        public const string LegacyPrefix = "NOX3-";

        public static string Export(CrosshairProfile p)
        {
            if (p == null) return "";
            p.ClampAll();

            bool hasDotCol = p.UseCustomDotColor;
            bool hasOutCol = (p.OutlineColorR != 0 || p.OutlineColorG != 0 || p.OutlineColorB != 0);
            bool hasOutOp = (p.OutlineOpacity != 90);
            bool hasRotOrFire = (p.RotationDeg != 0 || (p.FireExpand && p.FireExpandPx != 4));

            List<byte> buf = new List<byte>(18);
            buf.Add(0); // placeholder checksum

            buf.Add((byte)((p.PresetIndex & 0x0F) | (((p.Thickness - 1) & 0x07) << 4) | (p.CenterDot ? 0x80 : 0)));
            buf.Add((byte)p.ColorR);
            buf.Add((byte)p.ColorG);
            buf.Add((byte)p.ColorB);
            buf.Add((byte)(((p.Opacity - 15) & 0x7F) | (p.Outline ? 0x80 : 0)));
            buf.Add((byte)(((p.ArmLength - 2) & 0x1F) | (((p.OutlineThickness - 1) & 0x03) << 5) | (p.SmoothAA ? 0x80 : 0)));
            buf.Add((byte)((p.Gap & 0x1F) | (((p.CenterDotSize - 1) & 0x07) << 5)));

            int flags = (p.AdsMode & 0x03)
                      | (p.FireExpand ? 0x04 : 0)
                      | (p.GlowEnabled ? 0x08 : 0)
                      | (hasDotCol ? 0x10 : 0)
                      | (hasOutCol ? 0x20 : 0)
                      | (hasOutOp ? 0x40 : 0)
                      | (hasRotOrFire ? 0x80 : 0);
            buf.Add((byte)flags);

            if (hasDotCol)
            {
                buf.Add((byte)p.DotColorR);
                buf.Add((byte)p.DotColorG);
                buf.Add((byte)p.DotColorB);
            }
            if (hasOutCol)
            {
                buf.Add((byte)p.OutlineColorR);
                buf.Add((byte)p.OutlineColorG);
                buf.Add((byte)p.OutlineColorB);
            }
            if (hasOutOp)
            {
                buf.Add((byte)p.OutlineOpacity);
            }
            if (hasRotOrFire)
            {
                buf.Add((byte)p.RotationDeg);
                buf.Add((byte)p.FireExpandPx);
            }

            byte[] arr = buf.ToArray();
            arr[0] = ComputeChecksum8(arr, 1, arr.Length - 1);

            string b64 = Convert.ToBase64String(arr)
                .TrimEnd('=')
                .Replace('+', '-')
                .Replace('/', '_');

            return Prefix + b64;
        }

        public static bool TryImport(string rawCode, out CrosshairProfile profile, out string error)
        {
            profile = null;
            error = "";

            if (string.IsNullOrEmpty(rawCode))
            {
                error = "Cole um código NOX-... para importar.";
                return false;
            }

            string cleaned = rawCode.Trim().Replace("\r", "").Replace("\n", "").Replace(" ", "");
            if (cleaned.StartsWith(LegacyPrefix, StringComparison.OrdinalIgnoreCase))
            {
                return TryImportLegacyV3(cleaned, out profile, out error);
            }

            if (!cleaned.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
            {
                error = "Código inválido: precisa começar com NOX-.";
                return false;
            }

            string body = cleaned.Substring(Prefix.Length);
            if (body.Length < 10)
            {
                error = "Código incompleto ou corrompido.";
                return false;
            }

            byte[] packet;
            if (!TryDecodeUrlBase64(body, out packet, out error))
            {
                return false;
            }

            if (packet.Length < 9 || packet.Length > 32)
            {
                error = "Código inválido ou corrompido.";
                return false;
            }

            byte expected = ComputeChecksum8(packet, 1, packet.Length - 1);
            if (packet[0] != expected)
            {
                error = "Checksum inválido: o código foi alterado ou cortado.";
                return false;
            }

            int b1 = packet[1];
            int b5 = packet[5];
            int b6 = packet[6];
            int b7 = packet[7];
            int flags = packet[8];

            bool hasDotCol = (flags & 0x10) != 0;
            bool hasOutCol = (flags & 0x20) != 0;
            bool hasOutOp = (flags & 0x40) != 0;
            bool hasRotOrFire = (flags & 0x80) != 0;

            int expectedLen = 9 + (hasDotCol ? 3 : 0) + (hasOutCol ? 3 : 0) + (hasOutOp ? 1 : 0) + (hasRotOrFire ? 2 : 0);
            if (packet.Length != expectedLen)
            {
                error = "Código com tamanho inconsistente.";
                return false;
            }

            CrosshairProfile result = new CrosshairProfile();
            result.Name = "Mira Importada";
            result.PresetIndex = b1 & 0x0F;
            result.Thickness = ((b1 >> 4) & 0x07) + 1;
            result.CenterDot = (b1 & 0x80) != 0;

            result.ColorR = packet[2];
            result.ColorG = packet[3];
            result.ColorB = packet[4];

            result.Opacity = (b5 & 0x7F) + 15;
            result.Outline = (b5 & 0x80) != 0;

            result.ArmLength = (b6 & 0x1F) + 2;
            result.OutlineThickness = ((b6 >> 5) & 0x03) + 1;
            result.SmoothAA = (b6 & 0x80) != 0;

            result.Gap = b7 & 0x1F;
            result.CenterDotSize = ((b7 >> 5) & 0x07) + 1;

            result.AdsMode = flags & 0x03;
            result.FireExpand = (flags & 0x04) != 0;
            result.GlowEnabled = (flags & 0x08) != 0;
            result.UseCustomDotColor = hasDotCol;

            int cursor = 9;
            if (hasDotCol)
            {
                result.DotColorR = packet[cursor++];
                result.DotColorG = packet[cursor++];
                result.DotColorB = packet[cursor++];
            }
            if (hasOutCol)
            {
                result.OutlineColorR = packet[cursor++];
                result.OutlineColorG = packet[cursor++];
                result.OutlineColorB = packet[cursor++];
            }
            if (hasOutOp)
            {
                result.OutlineOpacity = packet[cursor++];
            }
            if (hasRotOrFire)
            {
                result.RotationDeg = packet[cursor++];
                result.FireExpandPx = packet[cursor++];
            }

            result.ClampAll();
            profile = result;
            return true;
        }

        private static bool TryDecodeUrlBase64(string body, out byte[] bytes, out string error)
        {
            bytes = null;
            error = "";
            string stdB64 = body.Replace('-', '+').Replace('_', '/');
            int mod = stdB64.Length % 4;
            if (mod == 2) stdB64 += "==";
            else if (mod == 3) stdB64 += "=";
            else if (mod == 1)
            {
                error = "Código corrompido (comprimento Base64 inválido).";
                return false;
            }

            try
            {
                bytes = Convert.FromBase64String(stdB64);
                return true;
            }
            catch
            {
                error = "Código corrompido (Base64 inválido).";
                return false;
            }
        }

        private static byte ComputeChecksum8(byte[] data, int offset, int length)
        {
            int sum = 0x5A;
            int end = offset + length;
            for (int i = offset; i < end; i++)
            {
                sum = ((sum * 31) ^ data[i]) & 0xFF;
            }
            return (byte)sum;
        }

        private static bool TryImportLegacyV3(string cleaned, out CrosshairProfile profile, out string error)
        {
            profile = null;
            error = "";
            string body = cleaned.Substring(LegacyPrefix.Length);
            if (body.Length < 4)
            {
                error = "Código incompleto ou corrompido.";
                return false;
            }

            byte[] packet;
            if (!TryDecodeUrlBase64(body, out packet, out error)) return false;
            if (packet.Length < 4)
            {
                error = "Código inválido ou vazio.";
                return false;
            }

            ushort expectedSum = (ushort)((packet[0] << 8) | packet[1]);
            byte[] rawBytes;
            try
            {
                using (MemoryStream input = new MemoryStream(packet, 2, packet.Length - 2))
                using (DeflateStream ds = new DeflateStream(input, CompressionMode.Decompress))
                using (MemoryStream outMs = new MemoryStream())
                {
                    byte[] buf = new byte[1024];
                    int read;
                    while ((read = ds.Read(buf, 0, buf.Length)) > 0)
                    {
                        outMs.Write(buf, 0, read);
                        if (outMs.Length > 16384)
                        {
                            error = "Código excede o tamanho permitido.";
                            return false;
                        }
                    }
                    rawBytes = outMs.ToArray();
                }
            }
            catch
            {
                error = "Não foi possível decodificar o código (dados corrompidos).";
                return false;
            }

            if (ComputeChecksum(rawBytes) != expectedSum)
            {
                error = "Checksum inválido: o código foi alterado ou cortado.";
                return false;
            }

            string text = Encoding.UTF8.GetString(rawBytes);
            string[] lines = text.Split('\n');
            CrosshairProfile result = new CrosshairProfile();
            bool hasAnyKey = false;

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0) continue;
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;

                string k = line.Substring(0, eq);
                string v = line.Substring(eq + 1);
                hasAnyKey = true;

                int n;
                if (k == "n") result.Name = v;
                else if (k == "p" && int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) result.PresetIndex = n;
                else if (k == "c") ParseRgb(v, ref result.ColorR, ref result.ColorG, ref result.ColorB);
                else if (k == "o" && int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) result.Opacity = n;
                else if (k == "a" && int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) result.ArmLength = n;
                else if (k == "t" && int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) result.Thickness = n;
                else if (k == "g" && int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) result.Gap = n;
                else if (k == "d") result.CenterDot = (v == "1");
                else if (k == "ds" && int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) result.CenterDotSize = n;
                else if (k == "dc") result.UseCustomDotColor = (v == "1");
                else if (k == "dcol") ParseRgb(v, ref result.DotColorR, ref result.DotColorG, ref result.DotColorB);
                else if (k == "ol") result.Outline = (v == "1");
                else if (k == "olt" && int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) result.OutlineThickness = n;
                else if (k == "olo" && int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) result.OutlineOpacity = n;
                else if (k == "olc") ParseRgb(v, ref result.OutlineColorR, ref result.OutlineColorG, ref result.OutlineColorB);
                else if (k == "gl") result.GlowEnabled = (v == "1");
                else if (k == "rot" && int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) result.RotationDeg = n;
                else if (k == "aa") result.SmoothAA = (v == "1");
                else if (k == "ads" && int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) result.AdsMode = n;
                else if (k == "fe") result.FireExpand = (v == "1");
                else if (k == "fep" && int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) result.FireExpandPx = n;
            }

            if (!hasAnyKey)
            {
                error = "Código sem dados de mira válidos.";
                return false;
            }

            result.ClampAll();
            profile = result;
            return true;
        }

        private static void ParseRgb(string csv, ref int r, ref int g, ref int b)
        {
            string[] parts = csv.Split(',');
            if (parts.Length != 3) return;
            int pr, pg, pb;
            if (int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out pr) &&
                int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out pg) &&
                int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out pb))
            {
                r = pr;
                g = pg;
                b = pb;
            }
        }

        private static ushort ComputeChecksum(byte[] data)
        {
            uint a = 1;
            uint b = 0;
            for (int i = 0; i < data.Length; i++)
            {
                a = (a + data[i]) % 251;
                b = (b + a) % 251;
            }
            return (ushort)((b << 8) | a);
        }
    }

    internal sealed class AppConfig
    {
        public bool Visible;
        public int ActiveProfileIndex;
        public int MonitorIndex;
        public bool ExcludeFromCapture;
        public bool ShowToastHud;
        public bool StartWithWindows;
        public bool StartMinimized;

        public Keys HotkeyToggle;
        public Keys HotkeyNextProfile;
        public Keys HotkeyCycleColor;
        public Keys HotkeyOpenEditor;

        public List<CrosshairProfile> Profiles;

        public AppConfig()
        {
            Visible = true;
            ActiveProfileIndex = 0;
            MonitorIndex = 0;
            ExcludeFromCapture = false;
            ShowToastHud = true;
            StartWithWindows = false;
            StartMinimized = false;
            HotkeyToggle = Keys.F8;
            HotkeyNextProfile = Keys.F9;
            HotkeyCycleColor = Keys.F10;
            HotkeyOpenEditor = Keys.Insert;
            Profiles = CreateDefaultProfiles();
        }

        public CrosshairProfile ActiveProfile
        {
            get
            {
                if (Profiles == null || Profiles.Count == 0)
                {
                    Profiles = CreateDefaultProfiles();
                }
                if (ActiveProfileIndex < 0 || ActiveProfileIndex >= Profiles.Count)
                {
                    ActiveProfileIndex = 0;
                }
                return Profiles[ActiveProfileIndex];
            }
        }

        public static List<CrosshairProfile> CreateDefaultProfiles()
        {
            List<CrosshairProfile> list = new List<CrosshairProfile>();

            CrosshairProfile dayz = new CrosshairProfile();
            dayz.Name = "DayZ Tático";
            dayz.PresetIndex = 0;
            dayz.ColorR = 0; dayz.ColorG = 255; dayz.ColorB = 59;
            dayz.Opacity = 95;
            dayz.ArmLength = 6;
            dayz.Thickness = 1;
            dayz.Gap = 0;
            dayz.CenterDot = false;
            dayz.Outline = true;
            dayz.OutlineThickness = 1;
            dayz.AdsMode = 1;
            list.Add(dayz);

            CrosshairProfile cs2 = new CrosshairProfile();
            cs2.Name = "CS2 / Valorant";
            cs2.PresetIndex = 2;
            cs2.ColorR = 0; cs2.ColorG = 240; cs2.ColorB = 255;
            cs2.Opacity = 95;
            cs2.ArmLength = 6;
            cs2.Thickness = 2;
            cs2.Gap = 3;
            cs2.CenterDot = true;
            cs2.CenterDotSize = 2;
            cs2.UseCustomDotColor = true;
            cs2.DotColorR = 255; cs2.DotColorG = 45; cs2.DotColorB = 45;
            cs2.Outline = true;
            cs2.OutlineThickness = 1;
            cs2.FireExpand = true;
            cs2.FireExpandPx = 4;
            list.Add(cs2);

            CrosshairProfile sniper = new CrosshairProfile();
            sniper.Name = "Sniper Dot";
            sniper.PresetIndex = 4;
            sniper.ColorR = 255; sniper.ColorG = 45; sniper.ColorB = 45;
            sniper.Opacity = 100;
            sniper.ArmLength = 5;
            sniper.Thickness = 2;
            sniper.CenterDot = true;
            sniper.CenterDotSize = 3;
            sniper.Outline = true;
            sniper.GlowEnabled = true;
            sniper.AdsMode = 3;
            list.Add(sniper);

            CrosshairProfile holo = new CrosshairProfile();
            holo.Name = "Holo CQB";
            holo.PresetIndex = 6;
            holo.ColorR = 255; holo.ColorG = 235; holo.ColorB = 0;
            holo.Opacity = 90;
            holo.ArmLength = 10;
            holo.Thickness = 2;
            holo.Gap = 4;
            holo.CenterDot = true;
            holo.CenterDotSize = 2;
            holo.UseCustomDotColor = true;
            holo.DotColorR = 255; holo.DotColorG = 45; holo.DotColorB = 45;
            holo.Outline = true;
            holo.SmoothAA = true;
            list.Add(holo);

            return list;
        }

        public static string GetWritableConfigPath()
        {
            string localPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, AppBranding.ConfigFileName);
            try
            {
                string dir = Path.GetDirectoryName(localPath);
                if (!string.IsNullOrEmpty(dir))
                {
                    string probe = Path.Combine(dir, ".write_test.tmp");
                    File.WriteAllText(probe, "ok");
                    File.Delete(probe);
                    return localPath;
                }
            }
            catch
            {
            }

            string appDataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NOXCrosshairPro");
            if (!Directory.Exists(appDataDir))
            {
                Directory.CreateDirectory(appDataDir);
            }
            return Path.Combine(appDataDir, AppBranding.ConfigFileName);
        }

        private static string FindExistingConfigPath()
        {
            string localPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, AppBranding.ConfigFileName);
            if (File.Exists(localPath)) return localPath;

            string appDataPath = Path.Combine(
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NOXCrosshairPro"),
                AppBranding.ConfigFileName);
            if (File.Exists(appDataPath)) return appDataPath;

            return localPath;
        }

        public static AppConfig Load()
        {
            AppConfig cfg = new AppConfig();
            try
            {
                string path = FindExistingConfigPath();
                if (!File.Exists(path))
                {
                    return cfg;
                }

                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                string currentSection = "";
                Dictionary<int, CrosshairProfile> loadedProfiles = new Dictionary<int, CrosshairProfile>();

                foreach (string rawLine in lines)
                {
                    string line = rawLine.Trim();
                    if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";")) continue;

                    if (line.StartsWith("[") && line.EndsWith("]"))
                    {
                        currentSection = line.Substring(1, line.Length - 2).Trim();
                        continue;
                    }

                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;

                    string key = line.Substring(0, eq).Trim();
                    string val = line.Substring(eq + 1).Trim();

                    if (currentSection == "General")
                    {
                        ParseGeneralKey(cfg, key, val);
                    }
                    else if (currentSection.StartsWith("Profile."))
                    {
                        int pIdx;
                        if (int.TryParse(currentSection.Substring(8), NumberStyles.Integer, CultureInfo.InvariantCulture, out pIdx) && pIdx >= 0)
                        {
                            CrosshairProfile prof;
                            if (!loadedProfiles.TryGetValue(pIdx, out prof))
                            {
                                prof = new CrosshairProfile();
                                loadedProfiles[pIdx] = prof;
                            }
                            ParseProfileKey(prof, key, val);
                        }
                    }
                }

                if (loadedProfiles.Count > 0)
                {
                    List<int> sortedKeys = new List<int>(loadedProfiles.Keys);
                    sortedKeys.Sort();
                    List<CrosshairProfile> list = new List<CrosshairProfile>();
                    foreach (int k in sortedKeys)
                    {
                        loadedProfiles[k].ClampAll();
                        list.Add(loadedProfiles[k]);
                    }
                    cfg.Profiles = list;
                }

                if (cfg.ActiveProfileIndex < 0 || cfg.ActiveProfileIndex >= cfg.Profiles.Count)
                {
                    cfg.ActiveProfileIndex = 0;
                }
                if (cfg.MonitorIndex < 0) cfg.MonitorIndex = 0;
            }
            catch
            {
            }
            return cfg;
        }

        private static void ParseGeneralKey(AppConfig cfg, string key, string val)
        {
            bool b;
            int n;
            Keys k;
            if (key == "Visible" && bool.TryParse(val, out b)) cfg.Visible = b;
            else if (key == "ActiveProfileIndex" && int.TryParse(val, out n)) cfg.ActiveProfileIndex = n;
            else if (key == "MonitorIndex" && int.TryParse(val, out n)) cfg.MonitorIndex = n;
            else if (key == "ExcludeFromCapture" && bool.TryParse(val, out b)) cfg.ExcludeFromCapture = b;
            else if (key == "ShowToastHud" && bool.TryParse(val, out b)) cfg.ShowToastHud = b;
            else if (key == "StartWithWindows" && bool.TryParse(val, out b)) cfg.StartWithWindows = b;
            else if (key == "StartMinimized" && bool.TryParse(val, out b)) cfg.StartMinimized = b;
            else if (key == "HotkeyToggle" && TryParseKey(val, out k)) cfg.HotkeyToggle = k;
            else if (key == "HotkeyNextProfile" && TryParseKey(val, out k)) cfg.HotkeyNextProfile = k;
            else if (key == "HotkeyCycleColor" && TryParseKey(val, out k)) cfg.HotkeyCycleColor = k;
            else if (key == "HotkeyOpenEditor" && TryParseKey(val, out k)) cfg.HotkeyOpenEditor = k;
        }

        private static bool TryParseKey(string val, out Keys key)
        {
            try
            {
                key = (Keys)Enum.Parse(typeof(Keys), val, true);
                return true;
            }
            catch
            {
                key = Keys.None;
                return false;
            }
        }

        private static void ParseProfileKey(CrosshairProfile p, string key, string val)
        {
            bool b;
            int n;
            if (key == "Name") p.Name = val;
            else if (key == "PresetIndex" && int.TryParse(val, out n)) p.PresetIndex = n;
            else if (key == "ColorR" && int.TryParse(val, out n)) p.ColorR = n;
            else if (key == "ColorG" && int.TryParse(val, out n)) p.ColorG = n;
            else if (key == "ColorB" && int.TryParse(val, out n)) p.ColorB = n;
            else if (key == "Opacity" && int.TryParse(val, out n)) p.Opacity = n;
            else if (key == "ArmLength" && int.TryParse(val, out n)) p.ArmLength = n;
            else if (key == "Thickness" && int.TryParse(val, out n)) p.Thickness = n;
            else if (key == "Gap" && int.TryParse(val, out n)) p.Gap = n;
            else if (key == "CenterDot" && bool.TryParse(val, out b)) p.CenterDot = b;
            else if (key == "CenterDotSize" && int.TryParse(val, out n)) p.CenterDotSize = n;
            else if (key == "UseCustomDotColor" && bool.TryParse(val, out b)) p.UseCustomDotColor = b;
            else if (key == "DotColorR" && int.TryParse(val, out n)) p.DotColorR = n;
            else if (key == "DotColorG" && int.TryParse(val, out n)) p.DotColorG = n;
            else if (key == "DotColorB" && int.TryParse(val, out n)) p.DotColorB = n;
            else if (key == "Outline" && bool.TryParse(val, out b)) p.Outline = b;
            else if (key == "OutlineThickness" && int.TryParse(val, out n)) p.OutlineThickness = n;
            else if (key == "OutlineOpacity" && int.TryParse(val, out n)) p.OutlineOpacity = n;
            else if (key == "OutlineColorR" && int.TryParse(val, out n)) p.OutlineColorR = n;
            else if (key == "OutlineColorG" && int.TryParse(val, out n)) p.OutlineColorG = n;
            else if (key == "OutlineColorB" && int.TryParse(val, out n)) p.OutlineColorB = n;
            else if (key == "GlowEnabled" && bool.TryParse(val, out b)) p.GlowEnabled = b;
            else if (key == "RotationDeg" && int.TryParse(val, out n)) p.RotationDeg = n;
            else if (key == "SmoothAA" && bool.TryParse(val, out b)) p.SmoothAA = b;
            else if (key == "CustomImagePath") p.CustomImagePath = val;
            else if (key == "CustomImageScale" && int.TryParse(val, out n)) p.CustomImageScale = n;
            else if (key == "OffsetX" && int.TryParse(val, out n)) p.OffsetX = n;
            else if (key == "OffsetY" && int.TryParse(val, out n)) p.OffsetY = n;
            else if (key == "AdsMode" && int.TryParse(val, out n)) p.AdsMode = n;
            else if (key == "FireExpand" && bool.TryParse(val, out b)) p.FireExpand = b;
            else if (key == "FireExpandPx" && int.TryParse(val, out n)) p.FireExpandPx = n;
        }

        public void Save()
        {
            try
            {
                List<string> lines = new List<string>();
                lines.Add("# " + AppBranding.AppName + " v" + AppBranding.Version);
                lines.Add("[General]");
                lines.Add("Visible=" + Visible.ToString());
                lines.Add("ActiveProfileIndex=" + ActiveProfileIndex.ToString(CultureInfo.InvariantCulture));
                lines.Add("MonitorIndex=" + MonitorIndex.ToString(CultureInfo.InvariantCulture));
                lines.Add("ExcludeFromCapture=" + ExcludeFromCapture.ToString());
                lines.Add("ShowToastHud=" + ShowToastHud.ToString());
                lines.Add("StartWithWindows=" + StartWithWindows.ToString());
                lines.Add("StartMinimized=" + StartMinimized.ToString());
                lines.Add("HotkeyToggle=" + HotkeyToggle.ToString());
                lines.Add("HotkeyNextProfile=" + HotkeyNextProfile.ToString());
                lines.Add("HotkeyCycleColor=" + HotkeyCycleColor.ToString());
                lines.Add("HotkeyOpenEditor=" + HotkeyOpenEditor.ToString());
                lines.Add("");

                for (int i = 0; i < Profiles.Count; i++)
                {
                    CrosshairProfile p = Profiles[i];
                    p.ClampAll();
                    lines.Add(string.Format("[Profile.{0}]", i));
                    lines.Add("Name=" + (p.Name ?? "Perfil"));
                    lines.Add("PresetIndex=" + p.PresetIndex.ToString(CultureInfo.InvariantCulture));
                    lines.Add("ColorR=" + p.ColorR.ToString(CultureInfo.InvariantCulture));
                    lines.Add("ColorG=" + p.ColorG.ToString(CultureInfo.InvariantCulture));
                    lines.Add("ColorB=" + p.ColorB.ToString(CultureInfo.InvariantCulture));
                    lines.Add("Opacity=" + p.Opacity.ToString(CultureInfo.InvariantCulture));
                    lines.Add("ArmLength=" + p.ArmLength.ToString(CultureInfo.InvariantCulture));
                    lines.Add("Thickness=" + p.Thickness.ToString(CultureInfo.InvariantCulture));
                    lines.Add("Gap=" + p.Gap.ToString(CultureInfo.InvariantCulture));
                    lines.Add("CenterDot=" + p.CenterDot.ToString());
                    lines.Add("CenterDotSize=" + p.CenterDotSize.ToString(CultureInfo.InvariantCulture));
                    lines.Add("UseCustomDotColor=" + p.UseCustomDotColor.ToString());
                    lines.Add("DotColorR=" + p.DotColorR.ToString(CultureInfo.InvariantCulture));
                    lines.Add("DotColorG=" + p.DotColorG.ToString(CultureInfo.InvariantCulture));
                    lines.Add("DotColorB=" + p.DotColorB.ToString(CultureInfo.InvariantCulture));
                    lines.Add("Outline=" + p.Outline.ToString());
                    lines.Add("OutlineThickness=" + p.OutlineThickness.ToString(CultureInfo.InvariantCulture));
                    lines.Add("OutlineOpacity=" + p.OutlineOpacity.ToString(CultureInfo.InvariantCulture));
                    lines.Add("OutlineColorR=" + p.OutlineColorR.ToString(CultureInfo.InvariantCulture));
                    lines.Add("OutlineColorG=" + p.OutlineColorG.ToString(CultureInfo.InvariantCulture));
                    lines.Add("OutlineColorB=" + p.OutlineColorB.ToString(CultureInfo.InvariantCulture));
                    lines.Add("GlowEnabled=" + p.GlowEnabled.ToString());
                    lines.Add("RotationDeg=" + p.RotationDeg.ToString(CultureInfo.InvariantCulture));
                    lines.Add("SmoothAA=" + p.SmoothAA.ToString());
                    lines.Add("CustomImagePath=" + (p.CustomImagePath ?? ""));
                    lines.Add("CustomImageScale=" + p.CustomImageScale.ToString(CultureInfo.InvariantCulture));
                    lines.Add("OffsetX=" + p.OffsetX.ToString(CultureInfo.InvariantCulture));
                    lines.Add("OffsetY=" + p.OffsetY.ToString(CultureInfo.InvariantCulture));
                    lines.Add("AdsMode=" + p.AdsMode.ToString(CultureInfo.InvariantCulture));
                    lines.Add("FireExpand=" + p.FireExpand.ToString());
                    lines.Add("FireExpandPx=" + p.FireExpandPx.ToString(CultureInfo.InvariantCulture));
                    lines.Add("");
                }

                string path = GetWritableConfigPath();
                File.WriteAllLines(path, lines.ToArray(), Encoding.UTF8);
            }
            catch
            {
            }
        }

        public static bool ApplyStartWithWindows(bool enable)
        {
            try
            {
                using (RegistryKey rk = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (rk == null) return false;
                    if (enable)
                    {
                        string exePath = Application.ExecutablePath;
                        rk.SetValue(AppBranding.RegistryRunKey, "\"" + exePath + "\"");
                    }
                    else
                    {
                        rk.DeleteValue(AppBranding.RegistryRunKey, false);
                    }
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }
    }
}
