using Godot;

[GlobalClass]
public partial class NPCScheduleEntry : Resource
{
    [Export] public string Id { get; set; } = "";
    [Export] public int StartMinute { get; set; } = 0;
    [Export] public int EndMinute { get; set; } = 1440;
    [Export] public Locations LocationId { get; set; } = Locations.City;
    [Export] public string SpawnPointId {get; set; } = "";
    [Export] public string Activity { get; set; } = "";

    public bool ContainsMinute(int minute)
    {
        if (StartMinute <= EndMinute)
            return minute >= StartMinute && minute < EndMinute;
        
        return minute >= StartMinute || minute < EndMinute;
    }
}