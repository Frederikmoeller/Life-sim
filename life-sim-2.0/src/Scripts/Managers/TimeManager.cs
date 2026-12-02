using System;
using Godot;
public partial class TimeManager : Node
{
    // public variables
    public int CurrentDay { get; private set; } = 1;
    public int CurrentMinute { get; private set; } = _morningStart;
    public int CurrentHour => CurrentMinute / 60;
    public int CurrentMinuteOfHour => CurrentMinute % 60;
    public DayTime CurrentPeriod => GetPeriod(CurrentMinute);
    public DayOfWeek CurrentWeekday => (DayOfWeek)((CurrentDay - 1) % 7); // day 1 = Monday

    public static TimeManager Instance { get; private set; }

    // Signals
    [Signal]
    public delegate void TimeAdvancedEventHandler(int previousDay, int previousMinute, int newDay, int newMinute);

    [Signal]
    public delegate void HourChangedEventHandler(int hour);

    [Signal]
    public delegate void PeriodChangedEventHandler(int period);

    [Signal]
    public delegate void DayChangedEventHandler(int day);

    [Signal]
    public delegate void MorningStartedEventHandler(int day);

    // private variables
    private const int _minutesPerDay = 1440;
    private const int _morningStart = 8 * 60;

    #region Godot functions
    public override void _Ready()
    {
        Instance = this;
    }

    public override void _ExitTree()
    {
        if (Instance == this)
            Instance = null;
    }
    #endregion

    #region public functions
    public void AdvanceMinutes(int minutes)
    {
        if (minutes < 0)
            return;

        int previousDay = CurrentDay;
        int previousMinute = CurrentMinute;
        DayTime previousPeriod = CurrentPeriod;

        int totalMinutes = CurrentMinute + minutes;
        CurrentDay += totalMinutes / _minutesPerDay;
        CurrentMinute = totalMinutes % _minutesPerDay;

        EmitSignal(SignalName.TimeAdvanced, previousDay, previousMinute, CurrentDay, CurrentMinute);

        if (previousDay != CurrentDay)
            EmitSignal(SignalName.DayChanged, CurrentDay);

        if (previousMinute / 60 != CurrentMinute / 60)
            EmitSignal(SignalName.HourChanged, CurrentHour);
        
        if (previousPeriod != CurrentPeriod)
            EmitSignal(SignalName.PeriodChanged, (int)CurrentPeriod);
    }
    public void Sleep()
    {
        int previousDay = CurrentDay;
        int previousMinute = CurrentMinute;
        DayTime previousPeriod = CurrentPeriod;

        if (CurrentMinute < 6 * 60)
        {
            CurrentMinute = _morningStart;
        }
        else
        {
            CurrentMinute = _morningStart;
            CurrentDay++;
        }

        EmitSignal(SignalName.TimeAdvanced, previousDay, previousMinute, CurrentDay, CurrentMinute);

        if (previousDay != CurrentDay)
            EmitSignal(SignalName.DayChanged, CurrentDay);

        if (previousMinute / 60 != CurrentMinute / 60)
            EmitSignal(SignalName.HourChanged, CurrentHour);

        if (previousPeriod != CurrentPeriod)
            EmitSignal(SignalName.PeriodChanged, (int)CurrentPeriod);
        
        EmitSignal(SignalName.MorningStarted, CurrentDay);
    }

    public void SetTime(int day, int minute)
    {
        if (day < 1)
            day = 1;

        if (minute < 0)
            minute = 0;

        int previousDay = CurrentDay;
        int previousMinute = CurrentMinute;
        DayTime previousPeriod = CurrentPeriod;

        CurrentDay = day + minute / _minutesPerDay;
        CurrentMinute = minute % _minutesPerDay;

        EmitSignal(SignalName.TimeAdvanced, previousDay, previousMinute, CurrentDay, CurrentMinute);

        if (previousDay != CurrentDay)
            EmitSignal(SignalName.DayChanged, CurrentDay);

        if (previousMinute / 60 != CurrentMinute / 60)
            EmitSignal(SignalName.HourChanged, CurrentHour);

        if (previousPeriod != CurrentPeriod)
            EmitSignal(SignalName.PeriodChanged, (int)CurrentPeriod);
    }

    public TimeData GetSaveData()
    {
        return new TimeData
        {
            CurrentDay = CurrentDay,
            CurrentMinute = CurrentMinute
        };
    }

    public void Load(TimeData data)
    {
        if (data == null)
            return;

        SetTime(data.CurrentDay, data.CurrentMinute);
    }
    #endregion

    #region private functions
    private DayTime GetPeriod(int minute)
    {
        if (minute >= 22 * 60 || minute < 6 * 60)
            return DayTime.Night;

        if (minute >= 17 * 60)
            return DayTime.Evening;

        if (minute >= 12 * 60)
            return DayTime.Midday;

        return DayTime.Morning;
    }
    #endregion
}

public class TimeData
{
    public int CurrentDay { get; set; }
    public int CurrentMinute { get; set; }
}