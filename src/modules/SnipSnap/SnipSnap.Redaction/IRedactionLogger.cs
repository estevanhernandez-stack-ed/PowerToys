// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Minimal logger interface — kept local so the redaction lib stays free of
// dependencies on Microsoft.Extensions.Logging (KTD-8: byte-identical between
// PowerToys and standalone paths; the standalone path can wire any logger
// without dragging extra packages into the redaction lib itself).
using System;

namespace SnipSnap.Redaction;

/// <summary>
/// Minimal logger surface used by <see cref="RedactionPipeline"/>. The host
/// (item 4 / item 6) supplies an adapter; the redaction lib never knows or
/// cares which concrete logger is in play.
/// </summary>
public interface IRedactionLogger
{
    void Warn(string message, Exception? exception = null);
}
