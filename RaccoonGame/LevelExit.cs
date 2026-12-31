using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using System.Numerics;
using Raylib_cs;

public class LevelExit : GameObject
{
    string to = "Hub/Hub1";
    string targetDoor = "";

    public override void LoadFromJson(JsonElement json)
    {
        base.LoadFromJson(json);
        if (json.TryGetProperty("to", out var t)) to = t.GetString() ?? to;
        if (json.TryGetProperty("targetDoor", out var d)) targetDoor = d.GetString() ?? "";
    }

    public override void Start()
    {
        Size = new Vector2(16, 16);
        ColliderSize = Size;
        DebugColor = Color.Orange;
    }

    public override void Update(float deltaTime)
    {
        if(!CurrentlyColliding!.OfType<Autumn>().Any()) return;

        Progress.Complete(Engine.Level.Id);
        LevelManager.RequestTransition(to, targetDoor);
    }
}