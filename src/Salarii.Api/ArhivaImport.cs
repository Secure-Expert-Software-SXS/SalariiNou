using Microsoft.AspNetCore.Http.Features;
using Salarii.Domeniu;
using Salarii.Import;
using Salarii.Servicii.ImportExcel;

namespace Salarii.Api;

/// <summary>
/// Arhiva ZIP a programului vechi, primită în corpul cererii. Se ține într-un fișier temporar care se șterge singur la
/// închidere (are CNP-uri), cu o limită de mărime. Se cere tipul „application/zip”, nu un formular: un formular al
/// altui site nu poate trimite așa ceva în numele super-adminului.
/// </summary>
public static class ArhivaImport
{
    /// <summary>Cea mai mare arhivă primită: dosarul unui spital mare, cu istoricul lui, încape.</summary>
    public const long MarimeMaxima = 2L << 30;

    public static async Task<Stream> DinCerereAsync(HttpContext ctx)
    {
        if (!string.Equals(ctx.Request.ContentType, "application/zip", StringComparison.OrdinalIgnoreCase))
        {
            throw new CerereInvalidaException("Trimiteți arhiva ZIP a dosarului programului vechi.");
        }
        if (ctx.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } limita)
        {
            limita.MaxRequestBodySize = MarimeMaxima;
        }
        var fisier = new FileStream(Path.Combine(Path.GetTempPath(), $"salarii_import_{Guid.NewGuid():N}.zip"), FileMode.CreateNew,
            FileAccess.ReadWrite, FileShare.None, 1 << 16, FileOptions.DeleteOnClose | FileOptions.Asynchronous);
        try
        {
            var tampon = new byte[1 << 16];
            long total = 0;
            int n;
            while ((n = await ctx.Request.Body.ReadAsync(tampon, ctx.RequestAborted)) > 0)
            {
                total += n;
                if (total > MarimeMaxima)
                {
                    throw new CerereInvalidaException($"Arhiva e prea mare (peste {MarimeMaxima >> 30} GB). Strângeți în ea doar dosarul programului vechi.");
                }
                await fisier.WriteAsync(tampon.AsMemory(0, n), ctx.RequestAborted);
            }
            if (total == 0)
            {
                throw new CerereInvalidaException("Arhiva e goală.");
            }
            fisier.Position = 0;
            return fisier;
        }
        catch
        {
            await fisier.DisposeAsync();
            throw;
        }
    }

    /// <summary>Cel mai mare fișier Excel primit la importul angajaților (un spital mare are câțiva MB).</summary>
    public const long MarimeMaximaExcel = 50L << 20;

    /// <summary>Fișierul Excel completat după model (importul angajaților), ținut în memorie: e mic.</summary>
    public static async Task<Stream> ExcelDinCerereAsync(HttpContext ctx)
    {
        if (!string.Equals(ctx.Request.ContentType, ImportDinExcel.TipContinut, StringComparison.OrdinalIgnoreCase))
        {
            throw new CerereInvalidaException("Trimiteți fișierul Excel (.xlsx) completat după model.");
        }
        if (ctx.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } limita)
        {
            limita.MaxRequestBodySize = MarimeMaximaExcel;
        }
        var fisier = new MemoryStream();
        var tampon = new byte[1 << 16];
        int n;
        while ((n = await ctx.Request.Body.ReadAsync(tampon, ctx.RequestAborted)) > 0)
        {
            if (fisier.Length + n > MarimeMaximaExcel)
            {
                throw new CerereInvalidaException($"Fișierul e prea mare (peste {MarimeMaximaExcel >> 20} MB). Trimiteți doar modelul completat.");
            }
            fisier.Write(tampon, 0, n);
        }
        if (fisier.Length == 0)
        {
            throw new CerereInvalidaException("Fișierul e gol.");
        }
        fisier.Position = 0;
        return fisier;
    }

    /// <summary>Greșelile arhivei sau ale fișierului Excel devin mesaje pentru super-admin (400), ca orice cerere imposibilă.</summary>
    public static T Ruleaza<T>(Func<T> f)
    {
        try
        {
            return f();
        }
        catch (ArhivaInvalidaException e)
        {
            throw new CerereInvalidaException(e.Message);
        }
        catch (FisierExcelInvalidException e)
        {
            throw new CerereInvalidaException(e.Message);
        }
    }

    public static async Task<T> RuleazaAsync<T>(Func<Task<T>> f)
    {
        try
        {
            return await f();
        }
        catch (ArhivaInvalidaException e)
        {
            throw new CerereInvalidaException(e.Message);
        }
        catch (FisierExcelInvalidException e)
        {
            throw new CerereInvalidaException(e.Message);
        }
    }
}
