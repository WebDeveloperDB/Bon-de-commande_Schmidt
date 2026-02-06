using PdfSharp.Fonts;
using System;
using System.IO;
using System.Linq;

namespace BonDeCommande.API.Pdf
{
    public class FileFontResolver : IFontResolver
    {
        public string DefaultFontName => "Arial";

        public byte[] GetFont(string faceName)
        {
            try
            {
                var files = Directory.GetFiles(@"C:\Windows\Fonts", "*.ttf");
                var fontName = faceName.ToLowerInvariant();

                string fontFile = null;

                // Simple mapping for common fonts
                if (fontName.Contains("arial"))
                {
                    if (fontName.Contains("bold") && fontName.Contains("italic")) fontFile = "arialbi.ttf";
                    else if (fontName.Contains("bold")) fontFile = "arialbd.ttf";
                    else if (fontName.Contains("italic")) fontFile = "ariali.ttf";
                    else fontFile = "arial.ttf";
                }
                else if (fontName.Contains("verdana"))
                {
                    if (fontName.Contains("bold") && fontName.Contains("italic")) fontFile = "verdanaz.ttf";
                    else if (fontName.Contains("bold")) fontFile = "verdanab.ttf";
                    else if (fontName.Contains("italic")) fontFile = "verdanai.ttf";
                    else fontFile = "verdana.ttf";
                }
                else if (fontName.Contains("courier new") || fontName.Contains("courier"))
                {
                    if (fontName.Contains("bold") && fontName.Contains("italic")) fontFile = "courbi.ttf";
                    else if (fontName.Contains("bold")) fontFile = "courbd.ttf";
                    else if (fontName.Contains("italic")) fontFile = "couri.ttf";
                    else fontFile = "cour.ttf";
                }
                // Fallback to Arial if not found
                else
                {
                    fontFile = "arial.ttf";
                }

                var path = Path.Combine(@"C:\Windows\Fonts", fontFile);
                if (File.Exists(path))
                {
                    return File.ReadAllBytes(path);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[WARNING] Font resolution failed for {faceName}: {ex.Message}");
            }

            return null; // Let PDFsharp handle the failure or fallback
        }

        public FontResolverInfo ResolveTypeface(string familyName, bool isBold, bool isItalic)
        {
            // Simply map the request to a unique internal name that GetFont will receive
            string faceName = familyName;

            if (isBold && isItalic) faceName += "-BoldItalic";
            else if (isBold) faceName += "-Bold";
            else if (isItalic) faceName += "-Italic";

            return new FontResolverInfo(faceName);
        }
    }
}
