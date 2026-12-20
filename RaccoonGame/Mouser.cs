using Raylib_cs;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using System.Text.Json;

public class Mouser : Enemy
{
    static Texture2D texture;
    static bool TextureLoaded = false;
    public HealthBar? healthBar;

    public override void EnemyStart()
    {
        if (!TextureLoaded)
        {
            texture = AssetManager.Texture("sprites/objects/mouse.png");
            TextureLoaded = true;
        }

        IsSolid = true;
        Graphic = new AnimatedSprite2D(texture, 8, 8);

        knockback = 2.5f;

        healthBar = new HealthBar(health);
        healthBar.DrawText = false;
        healthBar.DrawNumbers = false;


        var anim = (AnimatedSprite2D)Graphic;
        anim.AddAnimation("run", [0, 1], 0.05f, true);
        anim.Play("run", true);

    }

    public override void EnemyDraw()
    {
        if(health.CurrentHP < health.MaxHP)
            healthBar.Draw(Position + new Vector2(-16 + Size.X/2, -4), new Vector2(32, 6), Color.White); //draws when the enemy has already been damaged as to not clutter the screen with enemies we know have full health
    }

    public override void OnTakeDamage()
    {
        Velocity = new Vector2(-knockback * direction, -4);
    }

    public override void EnemyUpdate(float deltaTime)
    {
        Graphic?.FlipX = direction < 0;
    }

    public override void EnemyLoad(JsonElement json)
    {
        Size = new Vector2(8, 8);
    }
}