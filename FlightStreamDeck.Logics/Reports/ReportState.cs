using System.Collections.Generic;

namespace FlightStreamDeck.Logics.Reports;

public enum ReportStage { Ready, Sending, Waiting, Sent, Failed }

/// <param name="Code">The QR code for the form, a row of 0s and 1s for each line of it</param>
public record ReportState(ReportStage Stage, string? Url = null, IReadOnlyList<string>? Code = null, int Number = 0)
{
    public static readonly ReportState Ready = new(ReportStage.Ready);
}
