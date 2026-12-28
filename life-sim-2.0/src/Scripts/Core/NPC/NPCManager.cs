using System.Collections.Generic;
using Godot;

public partial class NPCManager : Node
{
    public static NPCManager Instance { get; private set; }

    [Export] public Godot.Collections.Array<NPCDefinition> Definitions { get; set; } = new();

    private readonly Dictionary<string, NPCDefinition> _definitions = new();
    private readonly Dictionary<string, NPCRuntimeState> _states = new();
    private readonly Dictionary<string, NPCActor> _actors = new();

    public override void _Ready()
    {
        Instance = this;
        ProcessMode = ProcessModeEnum.Always;

        foreach (NPCDefinition definition in Definitions)
            RegisterDefinition(definition);
        
        CallDeferred(nameof(ConnectToTimeManager));
    }

    public void RegisterDefinition(NPCDefinition definition)
    {
        if (definition == null || string.IsNullOrWhiteSpace(definition.Id))
        {
            GD.PushWarning("Attempted to register an invalid NPC definition.");
            return;
        }

        _definitions[definition.Id] = definition;
        if(!_states.ContainsKey(definition.Id))
        {
            _states[definition.Id] = new NPCRuntimeState
            {                
                NpcId = definition.Id,
                CurrentLocationId = definition.DefaultLocationId
            };
        }
    }
    public void RegisterActor(NPCActor actor)
    {
        if (actor == null || string.IsNullOrWhiteSpace(actor.NpcId))
            return;

        _actors[actor.NpcId] = actor;
    }

    public void UnregisterActor(NPCActor actor)
    {
        if (actor == null)
            return;

        if (_actors.TryGetValue(actor.NpcId, out NPCActor current) &&
            current == actor)
        {
            _actors.Remove(actor.NpcId);
        }
    }

    public NPCDefinition GetDefinition(string npcId)
    {
        _definitions.TryGetValue(npcId, out NPCDefinition definition);
        return definition;
    }

    public NPCRuntimeState GetState(string npcId)
    {
        _states.TryGetValue(npcId, out NPCRuntimeState state);
        return state;
    }

    public bool TryGetDefinition(string npcId, out NPCDefinition definition)
    {
        return _definitions.TryGetValue(npcId, out definition);
    }

    public bool TryGetState(string npcId, out NPCRuntimeState state)
    {
        return _states.TryGetValue(npcId, out state);
    }

    public void UpdateSchedules()
    {
        if (TimeManager.Instance == null)
            return;
        
        int currentMinute = TimeManager.Instance.CurrentMinute;

        foreach (NPCDefinition definition in _definitions.Values)
        {
            NPCScheduleEntry activeEntry = null;

            foreach (NPCScheduleEntry entry in definition.ScheduleEntries)
            {
                if (entry != null && entry.ContainsMinute(currentMinute))
                {
                    activeEntry = entry;
                    break;
                }
            }

            NPCRuntimeState state = _states[definition.Id];

            if (activeEntry != null)
            {
                state.CurrentLocationId = activeEntry.LocationId;
                state.CurrentScheduleEntryId = activeEntry.Id;
            }
            else
            {
                state.CurrentLocationId = definition.DefaultLocationId;
                state.CurrentScheduleEntryId = "";
            }
        }
    }

    public bool ApplyCorruptionChange(string npcId, float amount)
    {
        if (string.IsNullOrWhiteSpace(npcId) || !_states.TryGetValue(npcId, out NPCRuntimeState state))
        {
            GD.PushWarning($"Cannot change corruption: unknown NPC '{npcId}'.");
            return false;
        }

        if (float.IsNaN(amount) || float.IsInfinity(amount))
            return false;

        state.Corruption = Mathf.Clamp(state.Corruption + amount, 0f, 100f);
        return true;
    }

    public bool ApplyRelationshipChange(string npcId, int amount)
    {
        if (string.IsNullOrWhiteSpace(npcId) || !_states.TryGetValue(npcId, out NPCRuntimeState state))
        {
            GD.PushWarning($"Cannot change relationship: unknown NPC '{npcId}'.");
            return false;
        }

        state.RelationshipValue += amount;
        return true;
    }

    private void ConnectToTimeManager()
    {
        if (TimeManager.Instance == null)
            return;

        TimeManager.Instance.HourChanged += OnHourChanged;
        UpdateSchedules();
    }

    private void OnHourChanged(int hour)
    {
        UpdateSchedules();
            
        if (WorldManager.Instance?.CurrentScene is GameScene scene)
            RefreshActorsForScene(scene);
    }

    public void OnSceneLoaded(GameScene scene)
    {
        if (scene == null)
            return;

        UpdateSchedules();
        RefreshActorsForScene(scene);
    }

    private void RefreshActorsForScene(GameScene scene)
    {
        Node container = scene.GetNodeOrNull<Node>(scene.NPCContainerPath);

        if (GameManager.Instance.CurrentMode == GameMode.Sokoban)
            return;

        if (container == null)
        {
            GD.PushWarning($"No NPC container found in {scene.Name}.");
            return;
        }

        // Remove actors that should no longer exist in this scene.
        List<string> actorsToRemove = new();

        foreach (KeyValuePair<string, NPCActor> pair in _actors)
        {
            NPCActor actor = pair.Value;

            bool actorIsValid = actor != null && IsInstanceValid(actor);

            bool actorBelongsToScene = actorIsValid && scene.IsAncestorOf(actor);

            bool npcBelongsHere = _states.TryGetValue(pair.Key, out NPCRuntimeState state) && state.CurrentLocationId == scene.LocationId;

            if (!actorBelongsToScene || !npcBelongsHere)
            {
                if (actorIsValid)
                    actor.QueueFree();

                actorsToRemove.Add(pair.Key);
            }
        }

        foreach (string npcId in actorsToRemove)
            _actors.Remove(npcId);

        // Spawn or reposition NPCs that belong in this scene.
        foreach (NPCDefinition definition in _definitions.Values)
        {
            if (!_states.TryGetValue(definition.Id, out NPCRuntimeState state))
            {
                continue;
            }

            if (state.CurrentLocationId != scene.LocationId)
                continue;

            NPCScheduleEntry schedule = GetActiveSchedule(definition);

            string spawnPointId = schedule != null ? schedule.SpawnPointId : definition.DefaultSpawnPointId;

            if (string.IsNullOrWhiteSpace(spawnPointId))
                continue;

            SpawnPoint spawn = scene.GetNPCSpawnPoint(spawnPointId);

            if (spawn == null)
            {
                GD.PushWarning( $"Spawn point '{schedule.SpawnPointId}' not found for NPC '{definition.Id}'.");

                continue;
            }

            if (_actors.TryGetValue(definition.Id, out NPCActor existingActor) && existingActor != null && IsInstanceValid(existingActor))
            {
                existingActor.GlobalPosition = spawn.GlobalPosition;

                continue;
            }

            if (definition.ActorScene == null)
            {
                GD.PushWarning($"NPC '{definition.Id}' has no ActorScene.");

                continue;
            }

            NPCActor actor = definition.ActorScene.Instantiate<NPCActor>();

            actor.Definition = definition;
            container.AddChild(actor);
            actor.GlobalPosition = spawn.GlobalPosition;
        }
    }

    private NPCScheduleEntry GetActiveSchedule(NPCDefinition definition)
    {
        int minute = TimeManager.Instance.CurrentMinute;

        foreach (NPCScheduleEntry entry in definition.ScheduleEntries)
        {
            if (entry != null && entry.ContainsMinute(minute))
                return entry;
        }

        return null;
    }

    public override void _ExitTree()
    {
        if (TimeManager.Instance != null)
            TimeManager.Instance.HourChanged -= OnHourChanged;

        if (Instance == this)
            Instance = null;
    }

    public List<NPCData> CaptureState()
    {
        List<NPCData> result = new();

        foreach (NPCRuntimeState state in _states.Values)
        {
            result.Add(new NPCData
            {
                NpcId = state.NpcId,
                CurrentLocationId = state.CurrentLocationId,
                CurrentScheduleEntryId = state.CurrentScheduleEntryId,
                RelationshipValue = state.RelationshipValue,
                Corruption = state.Corruption,
                CompletedConversations = new(state.CompletedConversations), StoryFlags = new(state.StoryFlags)
            });
        }

        return result;
    }

    public void RestoreState(List<NPCData> data)
    {
        if (data == null)
            return;

        foreach (NPCData savedNpc in data)
        {
            if (savedNpc == null || string.IsNullOrWhiteSpace(savedNpc.NpcId))
            {
                continue;
            }

            if (!_states.TryGetValue(savedNpc.NpcId, out NPCRuntimeState state))
            {
                GD.PushWarning($"Save contains unknown NPC: {savedNpc.NpcId}");

                continue;
            }

            state.CurrentLocationId = savedNpc.CurrentLocationId;
            state.CurrentScheduleEntryId = savedNpc.CurrentScheduleEntryId ?? "";

            state.RelationshipValue = savedNpc.RelationshipValue;
            state.Corruption = savedNpc.Corruption;

            state.CompletedConversations.Clear();

            if (savedNpc.CompletedConversations != null)
            {
                foreach (string conversationId in savedNpc.CompletedConversations)
                {
                    if (!string.IsNullOrWhiteSpace(conversationId))
                        state.CompletedConversations.Add(conversationId);
                }
            }

            state.StoryFlags.Clear();

            if (savedNpc.StoryFlags != null)
            {
                foreach (string flag in savedNpc.StoryFlags)
                {
                    if (!string.IsNullOrWhiteSpace(flag))
                        state.StoryFlags.Add(flag);
                }
            }
        }
    }
}