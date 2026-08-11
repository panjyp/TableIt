namespace TableIt.Core.Models;

/// <summary>Ported from the VB6 "response" UDT — one valid response code for a question.</summary>
public sealed class ResponseCode
{
    public double RespVal { get; set; }
    public string RespText { get; set; } = "";
}
