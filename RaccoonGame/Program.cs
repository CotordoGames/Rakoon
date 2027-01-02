using Raylib_cs;
using System.Numerics;
using System.Diagnostics;

public enum GameState { Intro, Title, Playing, LevelSelect, Paused } //for stuff like the title screen
class Program
{
    public static string StartingRoom = "Tutorial/Level";

    public static Autumn player = new Autumn();
    public static Room level => Engine.Room;
    public static long gcBefore;
    public static Stopwatch sw = new();

    public static GameState state = GameState.Intro; //oooooooo new shiiiiiiiiiiiit
    static GameState previousState;
    static MenuDrawable pauseMenu = null!;
    static LevelSelect levelSelect = null!;
    public static bool QuitRequested = false;
    static IntroSequence intro = null!;
    static TitleScreen title = null!;

    public static GameCamera camera => Engine.Camera;

    //player health bar
    public static HealthBar PlayerHealthBar = new HealthBar(Autumn.health!);




    static void Main(string[] args)
    {
        Directory.SetCurrentDirectory(AppContext.BaseDirectory);


        // ---------- ENGINE INITIALIZATION ---------- //
        Engine.Initialize(
            windowTitle: "Autumn the Rakoon",
            windowWidth: 1280, windowHeight: 720,
            virtualWidth: 270, virtualHeight: 180,
            banksFolderPath: "assets/banks/Desktop",
            fontPath: "assets/sprites/rakoon.ttf",
            portraitAtlasPath: "assets/sprites/portraits.png"
            );

        Engine.Player = player;
        camera.SetTarget( player );

        //create the gameobjects
        ObjectRegistry.Register("door", () => new Door());
        ObjectRegistry.Register("text", () => new HUDTest());
        ObjectRegistry.Register("npc", () => new NPC());
        ObjectRegistry.Register("spring", () => new Spring());
        ObjectRegistry.Register("mouser", () => new Mouser());
        ObjectRegistry.Register("LevelExit", () => new LevelExit());

        //preload frequently used SFX
        Engine.Audio.PreloadSfx("jump");
        Engine.Audio.PreloadSfx("dash");
        Engine.Audio.PreloadSfx("hurt");
        Engine.Audio.PreloadSfx("land");
        Engine.Audio.PreloadSfx("landhard");
        Engine.Audio.PreloadSfx("spring");
        Engine.Audio.PreloadSfx("talk");
        Engine.Audio.PreloadSfx("cursor_move");
        Engine.Audio.PreloadSfx("cursor_fuckyou");

        DevConsole.Register("stress", (string[] a) =>
        {
            for (int i = 0; i < 4096; i++)
            {
                ObjectManager.AddObject(new StaticSolid());
            }
        });

        //when a room finishes loading, player will always be playing
        RoomLoader.RoomLoaded += lvl =>
        {
            Raylib.SetWindowTitle($"Autumn the Rakoon -- {lvl.Name} by {lvl.Author}");
            state = GameState.Playing;
        };

        //dialogue shit
        DialogueManager.Opened += () =>
        {
            player.state = Autumn.PlayerState.idle;
            player.CanMove = false;
        };

        DialogueManager.Closed += () =>
        {
            player.CanMove = true;
        };

        // ---------- GAME SPECIFIC SETUP ---------- //

        //camera = new GameCamera(screen.Width, screen.Height); //redef error
        intro = new IntroSequence(
                "assets/logos/rakoon.png",
                "assets/logos/cotordo.png",
                "assets/logos/fmod.png"
            );
        title = new TitleScreen();
        levelSelect = new LevelSelect();
        pauseMenu = new MenuDrawable(new()
        {
            new MenuButton("Resume", () => SetPaused(false)),
            new MenuButton("Respawn", () => {RoomLoader.Load(RoomLoader.CurrentRoom); SetPaused(false); }),
            new MenuButton("Quit to Title", QuitToTitle),
        }, spacing: 14, xStep: 0, outline: true, outlineColor: new Color(25, 16, 36));

        if (args.Length > 0)
        {
            StartingRoom = args[0];
        }

        DevConsole.Start();

        // ---------- MAIN LOOP ---------- //
        while (!Raylib.WindowShouldClose() && !QuitRequested)
        {
            UpdateGame(Raylib.GetFrameTime());
            DevConsole.Update();
            Engine.Update();
            Engine.Draw(DrawGame, DrawOverlay);

        }

        // ---------- SHUTDOWN ---------- //
        Engine.SaveConfig();
        Engine.ShutDown();
    }

    static void SetPaused(bool paused)
    {
        state = paused ? GameState.Paused : GameState.Playing;
        pauseMenu.Selected = 0;
        Engine.Ducked = paused ? true : false;
    }

    static void QuitToTitle()
    {
        SetPaused(false);
        state = GameState.Title;
        title.Enter();
        Raylib.SetWindowTitle("Autumn the Rakoon");
    }

    static void UpdateGame(float dt)
    {
        if(Raylib.IsKeyPressed(KeyboardKey.F8) && state != GameState.Intro
            && state != GameState.LevelSelect && !LevelManager.Transitioning)
        {
            if (state == GameState.Paused) SetPaused(false); //retores volume ass well
            previousState = state;
            levelSelect.Refresh();
            state = GameState.LevelSelect;
            return;
        }

        switch (state)
        {
            case GameState.Intro:
                intro.Update(dt);
                if (intro.Done) { intro.Unload(); state = GameState.Title; }
                break;

            case GameState.Title:
                title.Update(dt);
                break;

            case GameState.Playing:
                if(Raylib.IsKeyPressed(KeyboardKey.Escape) && !LevelManager.Transitioning)
                {
                    SetPaused(true);
                    break;
                }

                TitleCard.Update(dt);

                //measure performance
                gcBefore = GC.CollectionCount(0);
                sw.Restart();

                //update all object's logic
                ObjectManager.UpdateWorld(dt);

                sw.Stop();

                //end

                //update the dialogue manager
                DialogueManager.Update(dt);

                //update camera
                camera.Update(dt);

                RoomLoader.UpdateTransition(dt);
                HandleDeath();

                //reset the player if they go under
                if (player.Position.Y > (level.Height * RoomLoader.Tileset.TileSize) + 16)
                {
                    Death();
                }
                break;

            case GameState.Paused:
                if (Raylib.IsKeyPressed(KeyboardKey.Escape)) SetPaused(false);
                else pauseMenu.Update(dt);
                break;

            case GameState.LevelSelect:
                if (Raylib.IsKeyPressed(KeyboardKey.F8) || Raylib.IsKeyPressed(KeyboardKey.Escape)) state = previousState;
                else levelSelect.Update(dt);
                break;
        }
    }


    static void DrawGame()
    {
        if (state == GameState.Intro) { intro.Draw(); return; }
        if (state == GameState.Title) { title.Draw(); return; }
        if(state == GameState.LevelSelect) { levelSelect.Draw(); return; }

        //set the visible rectangle
        Rectangle currentCameraView = camera.GetViewRect();

        BackgroundRenderer.Draw(level, RoomLoader.Backgrounds, currentCameraView, Engine.Screen.Width, Engine.Screen.Height);

        Raylib.BeginMode2D(camera.RaylibCamera);

        //draw layer 1, the decor ish layer
        LevelRenderer.DrawLayer(level, level.Layer1, RoomLoader.Tileset, currentCameraView);

        //draw all of the objects
        ObjectManager.DrawWorld(currentCameraView);

        //draw layer 2
        LevelRenderer.DrawLayer(level, level.Layer2, RoomLoader.Tileset, currentCameraView);

        Raylib.EndMode2D();

        //draw the players health
        PlayerHealthBar.Draw(new Vector2(8, 8), new Vector2(48, 8), Color.White);

        //draw the text box
        DialogueManager.Draw();

        //level title card
        TitleCard.Draw();

        //draw the LM fade effect if we must
        if (LevelManager.Fade > 0f)
        {
            Raylib.DrawRectangle(0, 0, Engine.Screen.Width, Engine.Screen.Height, new Color((byte)0, (byte)0, (byte)0, (byte)(LevelManager.Fade * 255)));
        }

        #region pause menu drawing
        if (state == GameState.Paused)
        {
            Raylib.DrawRectangle(0, 0, Engine.Screen.Width, Engine.Screen.Height, new Color(0, 0, 0, 128));

            //outline for "paused"
            Raylib.DrawTextEx(Engine.Rakoon, "Paused", new Vector2((Engine.Screen.Width / 2) - (Raylib.MeasureTextEx(Engine.Rakoon, "Paused", 10f, 0f).X / 2) - 1, 8), 10f, 0f, new Color(25, 16, 36));
            Raylib.DrawTextEx(Engine.Rakoon, "Paused", new Vector2((Engine.Screen.Width / 2) - (Raylib.MeasureTextEx(Engine.Rakoon, "Paused", 10f, 0f).X / 2) + 1, 8), 10f, 0f, new Color(25, 16, 36));
            Raylib.DrawTextEx(Engine.Rakoon, "Paused", new Vector2((Engine.Screen.Width / 2) - (Raylib.MeasureTextEx(Engine.Rakoon, "Paused", 10f, 0f).X / 2), 9), 10f, 0f, new Color(25, 16, 36));
            Raylib.DrawTextEx(Engine.Rakoon, "Paused", new Vector2((Engine.Screen.Width / 2) - (Raylib.MeasureTextEx(Engine.Rakoon, "Paused", 10f, 0f).X / 2), 7), 10f, 0f, new Color(25, 16, 36));

            Raylib.DrawTextEx(Engine.Rakoon, "Paused", new Vector2((Engine.Screen.Width / 2) - (Raylib.MeasureTextEx(Engine.Rakoon, "Paused", 10f, 0f).X / 2), 8), 10f, 0f, Color.White);
            pauseMenu.Draw(new Vector2(110, 80), Vector2.Zero, Color.White);
        }
        #endregion
    }

    static void DrawOverlay()
    {
        Rectangle dest = Engine.Screen.DestRect;

        if (DebugFlags.Enabled && state == GameState.Playing)
        {
            float scale = dest.Width / Engine.Screen.Width;

            Camera2D dbgCam = camera.RaylibCamera;
            dbgCam.Zoom *= scale;
            dbgCam.Offset = new Vector2(dest.X, dest.Y) + dbgCam.Offset * scale;

            Raylib.BeginScissorMode((int)dest.X, (int)dest.Y, (int)dest.Width, (int)dest.Height);

            Raylib.BeginMode2D(dbgCam);
            ObjectManager.DrawDebugWorld(camera.GetViewRect(), 2.0f / dbgCam.Zoom);
            Raylib.EndMode2D();

            Raylib.EndScissorMode();
        }

        #region overlay drawing
        if (DebugFlags.Enabled && DebugFlags.Overlay)
        {
            Raylib.DrawRectangle((int)dest.X,
                (int)dest.Y,
                (int)dest.Width / 6,
                (int)dest.Height,
                new Color(0, 0, 0, 140));

            Raylib.DrawTextEx(ObjectManager.DebugFont,
                Raylib.GetFPS().ToString(),
                new Vector2((int)dest.X, (int)dest.Y),
                    Raylib.GetScreenHeight() / 45, 0,
                    new Color(0, 255, 0, 255));

            Raylib.DrawTextEx(ObjectManager.DebugFont,
                $"Player Velocity:\n" +
                $"X: {player.Velocity.X}\n" +
                $"Y: {player.Velocity.Y}",
                new Vector2((int)dest.X, (int)dest.Y + Raylib.GetScreenHeight() / 45),
                    Raylib.GetScreenHeight() / 45, 0, new Color(0, 255, 0, 255));

            Raylib.DrawTextEx(ObjectManager.DebugFont,
                $"Object Count: \n" +
                $"{ObjectManager.AllObjects.Count}\n" +
                $"{player.DashTimer}\n" +
                $"Hurt Cooldown: {player.hurtCooldownTimer}\n" +
                $"Object Time:\n" +
                $"{sw!.Elapsed.TotalMilliseconds}\n" +
                $"GC collection count:\n" +
                $"{GC.CollectionCount(0) - gcBefore}\n" +
                $"Managed heap: {GC.GetTotalMemory(false) / 1048576f:F1} MB\n" +
                $"Working set:  {Environment.WorkingSet / 1048576f:F1} MB",
                new Vector2((int)dest.X, (int)dest.Y + (Raylib.GetScreenHeight() / 45) * 4),
                    Raylib.GetScreenHeight() / 45, 0, new Color(0, 255, 0, 255));

        }
        #endregion
    }


    public static void Death()
    {
        Autumn.health?.TakeDamage(16);
        player.Velocity.Y = -10;
    }

    static void HandleDeath()
    {
        if (player.Position.Y <= (level.Height * RoomLoader.Tileset.TileSize) + 48) return;

        player.Position = new Vector2(level.SpawnPoint.X - player.Size.X / 2, level.SpawnPoint.Y - player.Size.Y / 2);
        player.Velocity = Vector2.Zero;
    }
}