using System.Text;

namespace TableIt.Core.IO;

internal static class CodePages
{
    public static readonly Encoding Cp1252 = Create();

    private static Encoding Create()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        return Encoding.GetEncoding(1252);
    }
}
