using Raylib_cs;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

public class TitleScreen
{
    MenuDrawable menu;
    Texture2D logo;
    Texture2D backGround;
    AnimatedSprite2D player;
    AnimatedSprite2D fire;

    public TitleScreen() {
        menu = new MenuDrawable(new List<MenuButton>
        {
            new MenuButton("Load Game", () => 
            {
                if(Progress.HasSave) RoomLoader.Load($"assets/levels/{Program.StartingRoom}");
                else Engine.Audio.PlayOneShot("cursor_fuckyou");
            }),
            new MenuButton("New Game", () =>
            {
                Progress.Reset();
                RoomLoader.Load($"assets/levels/{Program.StartingRoom}");
            }),
            new MenuButton("Quit", () => Program.QuitRequested = true),
        }, spacing: 14, xStep: 0, outline: true, outlineColor: new Color(25, 16, 35));

        Engine.Audio.PlayBGM("charred_maple_bark");
        logo = Raylib.LoadTexture("assets/logos/title.png");
        backGround = Raylib.LoadTexture("assets/logos/bg_title.png");
        player = new AnimatedSprite2D(Raylib.LoadTexture("assets/sprites/player/autumn.png"), 16, 16);
        fire = new AnimatedSprite2D(Raylib.LoadTexture("assets/sprites/title/fire.png"), 8, 8);
        player.AddAnimation("run", [0], 0.25f, loop: true);
        fire.AddAnimation("flame", [0, 1, 2], 0.125f, loop: true);
        player.Play("run", true);
        fire.Play("flame", true);

    }

    public void Update(float dt) 
    {
        menu.Update(dt);
        player.Update(dt);
        fire.Update(dt);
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
                128
            );

        Raylib.DrawTexture(backGround, 0, 0, Color.White);

        Raylib.DrawTextureV(logo, new Vector2(0, 0), Color.White);

        player.Draw(playerpos, new Vector2(16, 16), Color.White);

        fire.Draw(new Vector2(204, 136), new Vector2(8, 8), Color.White);

        menu.Draw(new Vector2(16, 96), Vector2.Zero, Color.White);
    }

    public void Enter() => Engine.Audio.PlayBGM("charred_maple_bark");
}