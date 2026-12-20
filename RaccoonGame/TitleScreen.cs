using Raylib_cs;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

public class TitleScreen
{
    MenuDrawable menu;
    Texture2D logo;
    AnimatedSprite2D player;

    public TitleScreen() {
        menu = new MenuDrawable(new List<MenuButton>
        {
            new MenuButton("New Game", () =>
            {
                RoomLoader.Load($"assets/levels/{Program.StartingLevel}");
            }),
            new MenuButton("Quit", () => Program.QuitRequested = true),
        }, spacing: 14, xStep: 0);

        Engine.Audio.PlayBGM("charred_maple_bark");
        logo = Raylib.LoadTexture("assets/logos/title.png");
        player = new AnimatedSprite2D(Raylib.LoadTexture("assets/sprites/player/autumn.png"), 16, 16);
        player.AddAnimation("run", [0, 5], 0.25f, loop: true);
        player.Play("run", true);

        //DialogueManager.TriggerDialogue(
        //    [
        //    "NOTICE: THIS IS A BUILD FOR PLAYTESTERS, SO IMPORTANT KEYBINDS COMING UP:",
        //    "Arrow Keys: Move",
        //    "Z: Jump",
        //    "X: Dash",
        //    "C: Hurt (for testing)",
        //    "P stands for pain. press it to spawn 2000 objects to test performance(engine should be able to handle about 100, 000 objects at 200fps)",
        //    "F1: toggle debug mode(and colliders automatically)",
        //    "F2: toggle debug overlay",
        //    "F3: toggle object labels",
        //    "F4: toggle camera zone triggers",
        //    "1: draw tile layer 1 toggle",
        //    "2: draw tile layer 2 toggle",
        //    "3: draw object layer toggle",
        //    "0: draw bg toggle"
        //    ],
        //    [0.01f, 0.01f, 0.01f, 0.01f, 0.01f, 0.01f, 0.01f, 0.01f, 0.01f, 0.01f, 0.01f, 0.01f, 0.01f, 0.01f],
        //    [-1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1], //should mean no portrait
        //    false,
        //    56,
        //    DialogueBoxType.DynamicNotice
        //    );

    }

    public void Update(float dt) 
    {
        menu.Update(dt);
        player.Update(dt);
    }

    public void Draw()
    {
        Raylib.ClearBackground(Color.Black);

        Vector2 logopos = new Vector2(
                (Engine.Screen.Width - logo.Width) / 2,
                ((Engine.Screen.Height - logo.Height) / 2) / 2
            );

        Vector2 playerpos = new Vector2(
                (Engine.Screen.Width - player.FrameWidth) / 2,
                ((Engine.Screen.Height - player.FrameHeight) / 2) * 1.5f
            );

        Raylib.DrawTextureV(logo, logopos, Color.White);

        player.Draw(playerpos, new Vector2(16, 16), Color.White);

        menu.Draw(new Vector2(90, 100), Vector2.Zero, new Color(200, 219, 223));
    }
}