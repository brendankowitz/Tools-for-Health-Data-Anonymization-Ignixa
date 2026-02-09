using System.Text;
using System.Text.RegularExpressions;
using Ignixa.Abstractions;
using Microsoft.Health.Fhir.Anonymizer.Core.Extensions;
using Microsoft.Health.Fhir.Anonymizer.Core.Models;
using Microsoft.Health.Fhir.Anonymizer.Core.Processors;

namespace Microsoft.Health.Fhir.Anonymizer.Core.Utility;

public class DateTimeUtility
{
    private static readonly int s_yearIndex = 1;
    private static readonly int s_monthIndex = 5;
    private static readonly int s_dayIndex = 7;
    private static readonly int s_timeIndex = 8;
    private static readonly int s_dateShiftSeed = 131;
    private static readonly int s_dateShiftRange = 50;
    private static readonly int s_ageThreshold = 89;

    private static readonly Regex s_dateRegex = new(
        @"([0-9]([0-9]([0-9][1-9]|[1-9]0)|[1-9]00)|[1-9]000)(-(0[1-9]|1[0-2])(-(0[1-9]|[1-2][0-9]|3[0-1]))?)?",
        RegexOptions.IgnorePatternWhitespace);

    private static readonly Regex s_dateTimeRegex = new(
        @"([0-9]([0-9]([0-9][1-9]|[1-9]0)|[1-9]00)|[1-9]000)(-(0[1-9]|1[0-2])(-(0[1-9]|[1-2][0-9]|3[0-1])(T([01][0-9]|2[0-3]):[0-5][0-9]:([0-5][0-9]|60)(\.[0-9]+)?(Z|(\+|-)((0[0-9]|1[0-3]):[0-5][0-9]|14:00)))?)?)?",
        RegexOptions.IgnorePatternWhitespace);

    private static readonly Regex s_timeRegex = new(@"([01][0-9]|2[0-3]):[0-5][0-9]:([0-5][0-9]|60)(\.[0-9]+)?");

    public static ProcessResult RedactDateNode(IElement node, bool enablePartialDatesForRedact = false)
    {
        var processResult = new ProcessResult();
        if (!node.IsDateNode() || string.IsNullOrEmpty(node?.Value?.ToString()))
        {
            return processResult;
        }

        if (enablePartialDatesForRedact)
        {
            var matchedGroups = s_dateRegex.Match(node.Value.ToString()!).Groups;
            if (matchedGroups[s_yearIndex].Captures.Any())
            {
                string yearOfDate = matchedGroups[s_yearIndex].Value;
                if (IndicateAgeOverThreshold(matchedGroups))
                {
                    ElementMutationHelper.ClearValue(node);
                }
                else
                {
                    ElementMutationHelper.SetValue(node, yearOfDate);
                }
            }
        }
        else
        {
            ElementMutationHelper.ClearValue(node);
        }

        processResult.AddProcessRecord(AnonymizationOperations.Redact, node);
        return processResult;
    }

    public static ProcessResult RedactDateTimeAndInstantNode(IElement node, bool enablePartialDatesForRedact = false)
    {
        var processResult = new ProcessResult();
        if ((!node.IsDateTimeNode() && !node.IsInstantNode()) ||
            string.IsNullOrEmpty(node?.Value?.ToString()))
        {
            return processResult;
        }

        if (enablePartialDatesForRedact)
        {
            var matchedGroups = s_dateTimeRegex.Match(node.Value.ToString()!).Groups;
            if (matchedGroups[s_yearIndex].Captures.Any())
            {
                string yearOfDateTime = matchedGroups[s_yearIndex].Value;
                if (IndicateAgeOverThreshold(matchedGroups))
                {
                    ElementMutationHelper.ClearValue(node);
                }
                else
                {
                    ElementMutationHelper.SetValue(node, yearOfDateTime);
                }
            }
        }
        else
        {
            ElementMutationHelper.ClearValue(node);
        }

        processResult.AddProcessRecord(AnonymizationOperations.Redact, node);
        return processResult;
    }

    public static ProcessResult RedactAgeDecimalNode(IElement node, bool enablePartialAgesForRedact = false)
    {
        var processResult = new ProcessResult();
        if (!node.IsAgeDecimalNode(parent: null) || string.IsNullOrEmpty(node?.Value?.ToString()))
        {
            return processResult;
        }

        if (enablePartialAgesForRedact)
        {
            if (int.Parse(node.Value.ToString()!) > s_ageThreshold)
            {
                ElementMutationHelper.ClearValue(node);
            }
        }
        else
        {
            ElementMutationHelper.ClearValue(node);
        }

        processResult.AddProcessRecord(AnonymizationOperations.Redact, node);
        return processResult;
    }

    public static ProcessResult ShiftDateNode(IElement node, string dateShiftKey, string dateShiftKeyPrefix, int? dateShiftFixedOffsetInDays, bool enablePartialDatesForRedact = false)
    {
        var processResult = new ProcessResult();
        if (!node.IsDateNode() || string.IsNullOrEmpty(node?.Value?.ToString()))
        {
            return processResult;
        }

        var matchedGroups = s_dateRegex.Match(node.Value.ToString()!).Groups;
        if (matchedGroups[s_dayIndex].Captures.Any() && !IndicateAgeOverThreshold(matchedGroups))
        {
            int offset = dateShiftFixedOffsetInDays ?? GetDateShiftValue(node, dateShiftKey, dateShiftKeyPrefix);
            ElementMutationHelper.SetValue(node, ShiftDateString(node.Value.ToString()!, offset));
            processResult.AddProcessRecord(AnonymizationOperations.Perturb, node);
        }
        else
        {
            processResult = RedactDateNode(node, enablePartialDatesForRedact);
        }

        return processResult;
    }

    public static ProcessResult ShiftDateTimeAndInstantNode(IElement node, string dateShiftKey, string dateShiftKeyPrefix, int? dateShiftFixedOffsetInDays, bool enablePartialDatesForRedact = false)
    {
        var processResult = new ProcessResult();
        if ((!node.IsDateTimeNode() && !node.IsInstantNode()) ||
            string.IsNullOrEmpty(node?.Value?.ToString()))
        {
            return processResult;
        }

        var matchedGroups = s_dateTimeRegex.Match(node.Value.ToString()!).Groups;
        if (matchedGroups[s_dayIndex].Captures.Any() && !IndicateAgeOverThreshold(matchedGroups))
        {
            int offset = dateShiftFixedOffsetInDays ?? GetDateShiftValue(node, dateShiftKey, dateShiftKeyPrefix);
            if (matchedGroups[s_timeIndex].Captures.Any())
            {
                var newDate = ShiftDateString(node.Value.ToString()!, offset);
                var timestamp = matchedGroups[s_timeIndex].Value;
                var timeMatch = s_timeRegex.Match(timestamp);
                if (timeMatch.Captures.Any())
                {
                    string time = timeMatch.Captures.First().Value;
                    string newTime = Regex.Replace(time, @"\d", "0");
                    timestamp = timestamp.Replace(time, newTime);
                }
                ElementMutationHelper.SetValue(node, $"{newDate}{timestamp}");
            }
            else
            {
                ElementMutationHelper.SetValue(node, ShiftDateString(node.Value.ToString()!, offset));
            }
            processResult.AddProcessRecord(AnonymizationOperations.Perturb, node);
        }
        else
        {
            processResult = RedactDateTimeAndInstantNode(node, enablePartialDatesForRedact);
        }

        return processResult;
    }

    private static bool IndicateAgeOverThreshold(GroupCollection groups)
    {
        int year = int.Parse(groups[s_yearIndex].Value);
        int month = groups[s_monthIndex].Captures.Any() ? int.Parse(groups[s_monthIndex].Value) : 1;
        int day = groups[s_dayIndex].Captures.Any() ? int.Parse(groups[s_dayIndex].Value) : 1;
        int age = DateTime.Now.Year - year -
            (DateTime.Now.Month < month || (DateTime.Now.Month == month && DateTime.Now.Day < day) ? 1 : 0);

        return age > s_ageThreshold;
    }

    private static int GetDateShiftValue(IElement node, string dateShiftKey, string dateShiftKeyPrefix)
    {
        if (string.IsNullOrEmpty(dateShiftKeyPrefix))
        {
            dateShiftKeyPrefix = TryGetResourceId(node);
        }

        int offset = 0;
        var bytes = Encoding.UTF8.GetBytes(dateShiftKeyPrefix + dateShiftKey);
        foreach (byte b in bytes)
        {
            offset = (offset * s_dateShiftSeed + b) % (2 * s_dateShiftRange + 1);
        }

        offset -= s_dateShiftRange;

        return offset;
    }

    private static string TryGetResourceId(IElement node)
    {
        // Walk up through locations to find the resource root.
        // Since IElement has no Parent, we try to find the id from the node's location path.
        // The id is typically at the resource root level.
        return node.GetNodeId();
    }

    private static bool IsDateTimeWithOffset(string value)
    {
        return value.Contains('T') || value.EndsWith("Z", StringComparison.OrdinalIgnoreCase) ||
               Regex.IsMatch(value, @"\+\d{2}:\d{2}$") || Regex.IsMatch(value, @"-\d{2}:\d{2}$");
    }

    private static string ShiftDateString(string value, int offset)
    {
        if (IsDateTimeWithOffset(value))
        {
            return DateTimeOffset.Parse(value).AddDays(offset).ToString("yyyy-MM-dd");
        }
        else
        {
            return DateTime.Parse(value).AddDays(offset).ToString("yyyy-MM-dd");
        }
    }
}
