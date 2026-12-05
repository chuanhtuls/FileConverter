// <copyright file="PdfCompressor.cs" company="AAllard">License: http://www.gnu.org/licenses/gpl.html GPL version 3.</copyright>

namespace FileConverter.ConversionJobs
{
    using System;
    using System.Diagnostics;
    using System.IO;
    using System.Reflection;

    using Debug = FileConverter.Diagnostics.Debug;

    public static class PdfCompressor
    {
        /// <summary>
        /// Writes a downsampled copy of a pdf with Ghostscript. The input is copied as is if the result is not smaller.
        /// </summary>
        public static void Compress(string inputPath, string outputPath, ConversionPreset preset)
        {
            int dpi = preset.GetSettingsValue<int>(ConversionPreset.ConversionSettingKeys.PdfDpi);
            if (dpi <= 0)
            {
                dpi = 150;
            }

            string applicationDirectory = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            string tempPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");

            string arguments =
                "-dSAFER -dBATCH -dNOPAUSE -dQUIET -sDEVICE=pdfwrite -dCompatibilityLevel=1.5 " +
                "-dPDFSETTINGS=/ebook -dAutoRotatePages=/None -dFastWebView=true " +
                $"-dDownsampleColorImages=true -dColorImageResolution={dpi} -dColorImageDownsampleThreshold=1.0 " +
                $"-dDownsampleGrayImages=true -dGrayImageResolution={dpi} -dGrayImageDownsampleThreshold=1.0 " +
                $"\"-sOutputFile={tempPath.Replace("%", "%%")}\" \"{inputPath}\"";

            try
            {
                ProcessStartInfo startInfo = new ProcessStartInfo(Path.Combine(applicationDirectory, "gswin64c.exe"), arguments)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                };

                using (Process process = Process.Start(startInfo))
                {
                    process.WaitForExit();
                    if (process.ExitCode != 0)
                    {
                        throw new Exception($"Ghostscript failed with exit code {process.ExitCode}.");
                    }
                }

                bool isSmaller = new FileInfo(tempPath).Length < new FileInfo(inputPath).Length;
                Debug.Log($"Compress pdf at {dpi}dpi, smaller: {isSmaller}.");
                if (isSmaller)
                {
                    File.Copy(tempPath, outputPath, true);
                }
                else if (inputPath != outputPath)
                {
                    File.Copy(inputPath, outputPath, true);
                }
            }
            finally
            {
                File.Delete(tempPath);
            }
        }
    }
}
