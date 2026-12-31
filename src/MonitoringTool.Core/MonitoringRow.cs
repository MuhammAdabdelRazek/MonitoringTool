namespace MonitoringTool.Core;
public sealed record MonitoringRow(string Metric, int Value, int Threshold, string State, string Updated);
