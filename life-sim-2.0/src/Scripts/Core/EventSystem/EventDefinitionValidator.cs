using System;
using System.Collections.Generic;

public static class EventDefinitionValidator
{
    public static List<string> Validate(EventDefinition definition)
    {
        List<string> errors = new();

        if (definition == null)
        {
            errors.Add("Event definition is null.");
            return errors;
        }

        string label = string.IsNullOrWhiteSpace(definition.EventId)
            ? "<empty event ID>"
            : definition.EventId.Trim();

        if (string.IsNullOrWhiteSpace(definition.EventId))
            errors.Add("EventId must not be empty.");

        if (string.IsNullOrWhiteSpace(definition.DialogicTimelinePath))
            errors.Add($"{label}: DialogicTimelinePath is required.");

        if (definition.Outcomes == null || definition.Outcomes.Count == 0)
        {
            errors.Add($"{label}: At least one outcome is required.");
        }
        else
        {
            HashSet<string> ids = new(StringComparer.Ordinal);

            for (int i = 0; i < definition.Outcomes.Count; i++)
            {
                EventOutcome outcome = definition.Outcomes[i];

                if (outcome == null)
                {
                    errors.Add($"{label}: Outcome {i} is null.");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(outcome.OutcomeId))
                {
                    errors.Add($"{label}: Outcome {i} has an empty ID.");
                    continue;
                }

                if (!ids.Add(outcome.OutcomeId.Trim()))
                    errors.Add($"{label}: Duplicate outcome ID '{outcome.OutcomeId}'.");

                if (outcome.Consequences == null)
                    errors.Add($"{label}: Outcome '{outcome.OutcomeId}' has a null consequence list.");
            }

            if (definition.IsForcedEvent)
            {
                bool hasResistance = false;

                foreach (EventOutcome outcome in definition.Outcomes)
                {
                    if (outcome != null &&
                        string.Equals(
                            outcome.OutcomeId?.Trim(),
                            definition.ResistanceOutcomeId?.Trim(),
                            StringComparison.Ordinal))
                    {
                        hasResistance = true;
                        break;
                    }
                }

                if (string.IsNullOrWhiteSpace(definition.ResistanceOutcomeId) ||
                    !hasResistance)
                {
                    errors.Add(
                        $"{label}: Forced event must reference a defined resistance outcome.");
                }
            }
        }

        return errors;
    }
}