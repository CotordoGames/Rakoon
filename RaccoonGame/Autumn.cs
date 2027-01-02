using Raylib_cs;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Numerics;
using System.Reflection.Metadata;
using System.Text;

public class Autumn : GameObject
{
    //ground movement values, changed to be uncapped and have friction instead
    public const float WalkAcceleration = 6f;
    public const float RunAcceleration = 8f;
    public const float GroundDrag = 2f;
    public const float GroundFriction = 12f;
    public float LastAirVelocity = 0f;

    //air movement values-- no speed needed now
    public const float AirAcceleration = 5.5f;
    public const float AirTurnAcceleration = 9f;
    public const float AirFriction = 0.75f;
    public const float AirDrag = 1f;
    public const float MaxAirSpeed = 3.25f;

    //general movement values
    public const float JumpForce = 5.0f;
    public const float AirJumpForce = 4.36f;
    public const float JumpCutoff = 4.0f;
    public const int Jumps = 1;
    public int CurrentJumps = 2;
    public float Gravity = 18;
    public float FallGravity = 28;
    public const float MaxFallSpeed = 8f;
    public bool WasGrounded = false;

    //dash
    public bool isDashing = false;
    public float DashSpeed = 4.0f;
    public const float DashCoolDown = 0.25f;
    public float DashTimer = DashCoolDown;

    //wall jump
    public const float WallSlideMaxSpeed = 0.75f;
    const float WallSlideDecel = 32f;
    public Vector2 WallJumpForce = new Vector2(3.0f, 5.0f);
    public const float WallJumpLockDuration = 0.15f;
    float wallJumpLockTimer = 0f;
    bool wallSliding = false;
    bool climbing = false;

    public const float ClimbSpeed = 2.0f;

    //"feel good" values
    const float CoyoteTime = 0.1f;
    const float JumpBufferTime = 0.1f;
    const float ApexThresHold = 1.5f;
    const float ApexGravityMult = 0.4f;
    const float HurtCooldown = 1.0f;

    //timers
    float coyoteTimer = 0f;
    float jumpBufferTimer = 0f;
    float squashTimer = 0f;
    public float hurtCooldownTimer = 0f;
    const float WallCoyoteTime = 0.12f;
    float wallCoyoteTimer = 0f;
    int lastWallDir = 0;
    const float BounceCoolDown = 0.01f;
    float bounceCoolDownTimer = 0f;

    //health
    public static HealthSystem? health;
    public static bool isDead = false;
    static Vector2 deathPos;
    static Vector2 deathVel;

    static Texture2D texture;
    static bool TextureLoaded = false;

    public PlayerState state;

    public Autumn() 
    {
        health = new HealthSystem(48, HandleDeath, HandleTakeDamage);
    }

    //tracks the players state
    public enum PlayerState
    {
        idle, jump, fall, walk, dash, wallSlide, climb
    }
    public override void Start()
    {

        Layer = Layers.Player;
        //set the player to solid; make sure the texture is loaded
        IsSolid = true;

        //set important object values
        CanMove = true;
        DebugColor = Color.Blue;

        //branch; if yuri mode is true, then the player plays as cubon
        if (Engine.Config.YuriMode)
        {
            if (!TextureLoaded)
            {
                texture = AssetManager.Texture("sprites/player/cubon.png");
                TextureLoaded = true;
            }

            //tailored to cubon
            Size = new Vector2(16, 24);
            ColliderSize = new Vector2(10, 14);
            ColliderOffset = new Vector2(2, 10);
            //BuildPoints(1, 3);

            //set the graphic to the texture
            Graphic = new AnimatedSprite2D(texture, 16, 24);


        }
        else
        {
            if (!TextureLoaded)
            {
                texture = AssetManager.Texture("sprites/player/autumn.png");
                TextureLoaded = true;
            }

            //tailored to autumn
            Size = new Vector2(16, 16);
            ColliderSize = new Vector2(8, 12);
            ColliderOffset = new Vector2(4, 4);
            //BuildPoints(1, 3);

            //set the graphic to the texture
            Graphic = new AnimatedSprite2D(texture, 16, 16);

        }

        //initialize the animator and create animations
        var anim = (AnimatedSprite2D)Graphic;
        anim.AddAnimation("idle", new[] { 0 }, 1f);
        anim.AddAnimation("walk", new[] { 0, 5 }, 0.08f);
        anim.AddAnimation("jump", new[] { 1, 2, 3, 4, 5 }, 0.08f, loop: false);
        anim.AddAnimation("dash", new[] { 6, 7, 8 }, 0.1f, loop: false);
        anim.AddAnimation("fall", new[] { 9 }, 0.08f, loop: true);
        anim.AddAnimation("slide", new[] { 11 }, 1f);
        anim.AddAnimation("climb", new[] { 12, 13 }, 0.1f);
        anim.Play("idle");

        state = PlayerState.idle;
        //test
    }

    public override void Update(float dt)
    {
        if(!CanMove) return;
        
        if (isDead)
        {
            Position = deathPos;
            Velocity = deathVel;
            isDead = false;
        }

        //update the current direction each frame
        float directionX = Raylib.IsKeyDown(Engine.Config.Right) - Raylib.IsKeyDown(Engine.Config.Left);
        float directionY = Raylib.IsKeyDown(Engine.Config.Down) - Raylib.IsKeyDown(Engine.Config.Up);

        #region timer updates
        //update the wall jump lock timer
        if (wallJumpLockTimer > 0f) wallJumpLockTimer -= dt;
        if (hurtCooldownTimer > 0f) hurtCooldownTimer = MathF.Max(0f, hurtCooldownTimer - dt);

        //update coyote time and jump buffer
        coyoteTimer = IsGrounded ? CoyoteTime : coyoteTimer - dt;
        jumpBufferTimer = Raylib.IsKeyPressed(Engine.Config.Jump) ? JumpBufferTime : jumpBufferTimer - dt;
        #endregion

        #region hurt color update and check
        if (hurtCooldownTimer > 0f)
        {
            TintColor = new Color(0xFF, 0xF0, 0xF0, 0xB0);
        }
        else
        {
            TintColor = Color.White;
        }
        #endregion

        


        //cut velocity for when the player releases the jump key
        if(Raylib.IsKeyReleased(Engine.Config.Jump) && Velocity.Y < 0f && wallJumpLockTimer <= 0f)
        {
            Velocity.Y /= JumpCutoff;
        }

        #region landing sound math and checks
        if (!WasGrounded && !IsGrounded)
        {
            LastAirVelocity = Velocity.Y;
        }

        if (!WasGrounded && IsGrounded)
        {
            if(LastAirVelocity >= 8)
            {
                Program.camera.TriggerCameraShake(2.5f, 50, 0.2f);
                Engine.Audio.PlayOneShot("landhard");
            }
            else
            {
                Engine.Audio.PlayOneShot("land");
            }
        }
        #endregion

        TryStartDash(directionX);
        UpdateDash(dt);


        #region ladder logic
        //"alright, I know this looks BAD, bu-" *death noises*
        //LADDER LOGIC:

        var ladders = CurrentlyColliding!.OfType<Ladder>().ToList();                //all ladders the player is currently colliding with
        var lowest = ladders.MaxBy(l => l.BoundingBox.Y + l.BoundingBox.Height);    //the ladder on the list that goes the lowest(in world space)
        bool up = Raylib.IsKeyDown(Engine.Config.Up);                               //whether we should move up
        bool down = Raylib.IsKeyDown (Engine.Config.Down);                          //take a royal guess
        float feet = BoundingBox.Y + BoundingBox.Height;                            //the position of the players feet(if i ever see phrase being used outside of this context I'm killing myself)

        bool ladderAbove = ladders.Any(l => l.BoundingBox.Y < feet - 1);            //is there ladder a bove the player?
        bool ladderBelow =                                                          //once again, take a royal guess
            lowest != null && 
            lowest.BoundingBox.Y + lowest.BoundingBox.Height > feet + 1;

        bool blockedBelow =                                                         //whether the player can move downward
            IsGrounded && 
            !(GroundObject is SemiSolidRect && ladderBelow);

        //whether to start climbing
        if((up && ladderAbove && Velocity.Y >= -ClimbSpeed) || (down && lowest != null && !blockedBelow))
            climbing = true;

        //whether to jump off the ladder
        if(lowest == null || isDashing || (down && !up && blockedBelow))
            climbing = false;

        //you can jump fully off of the ladder ;) you're welcome
        if (climbing) 
        { 
            coyoteTimer = CoyoteTime; 

            //center collider on the ladder
            Position.X = lowest!.BoundingBox.X + lowest.BoundingBox.Width / 2 - ColliderOffset.X - ColliderSize.X / 2;
        }

        //see? that ladder logic wasnt so bad, now was it?

        #endregion

        #region wall jump check
        if (!IsGrounded && (IsTouchingWallLeft || IsTouchingWallRight))
        {
            wallCoyoteTimer = WallCoyoteTime;
            lastWallDir = IsTouchingWallLeft ? -1 : 1;
        }
        else wallCoyoteTimer -= dt;
        #endregion

        //update the current state to change how the players values get update this frame
        DetermineState(directionX);

        #region spring loop
        foreach (Spring spring in CurrentlyColliding!.OfType<Spring>())
        {
            if(bounceCoolDownTimer > 0)
            {
                bounceCoolDownTimer -= dt;
                return;
            }

            if (state == PlayerState.dash) { state = PlayerState.idle;  return; }
            Engine.Audio.PlayOneShot("spring");
            spring.anim!.Play("bounce");
            if (Raylib.IsKeyDown(Engine.Config.Jump))
            {
                Velocity.Y = -spring.BounceHeight * 1.25f;
            }
            else
            {
                Velocity.Y = -spring.BounceHeight;
            }
            bounceCoolDownTimer = BounceCoolDown;
        }
        #endregion

        #region enemy loop
        foreach (Enemy enem in CurrentlyColliding!.OfType<Enemy>())
        {
            if (state == PlayerState.dash)
            {
                if (enem.DamageCoolDownTimer <= 0) enem.health.TakeDamage(5);
            }
            else if (hurtCooldownTimer <= 0)
            {
                climbing = false;
                state = PlayerState.fall;
                health?.TakeDamage(4);
                Velocity = new Vector2(enem.direction * enem.knockback, -4);
                hurtCooldownTimer = HurtCooldown;
            }
        }
        #endregion

        #region state switch case
        switch (state)
        {
            case PlayerState.idle:
                Velocity.X = MoveToward(Velocity.X, 0f, GroundFriction * dt);
                break;

            case PlayerState.walk:
                if (IsGrounded) CurrentJumps = Jumps;
                GroundMove(directionX, WalkAcceleration, dt);
                break;

            case PlayerState.jump:
                AirMove(directionX, dt);
                ApplyGravity(dt);
                break;

            case PlayerState.fall:
                AirMove(directionX, dt);
                ApplyGravity(dt);
                break;

            case PlayerState.dash:
                Velocity.X = DashSpeed * (Graphic!.FlipX ? -1 : 1);
                Velocity.Y = 0;

                if (Raylib.IsKeyPressed(Engine.Config.Jump) && isDashing){
                    isDashing = !isDashing;
                    DashTimer = DashCoolDown;
                }
                break;

            case PlayerState.wallSlide:
                Velocity.X = 0;
                if (Raylib.IsKeyDown(Engine.Config.Run))
                {
                    Velocity.Y = MoveToward(Velocity.Y, 0.02505125f, WallSlideDecel * dt);
                }
                else
                {
                    Velocity.Y = MoveToward(Velocity.Y, WallSlideMaxSpeed, WallSlideDecel * dt);
                }
                CurrentJumps = Jumps;
                break;

            case PlayerState.climb:
                Velocity.X = 0;
                Velocity.Y = directionY * ClimbSpeed;
                CurrentJumps = Jumps;
                if (Graphic != null) Graphic.FlipY = false;
                break;
        }
        #endregion

        if (IsGrounded && state is not (PlayerState.walk))
        {
            CurrentJumps = Jumps;
        }

        TryJump();
        UpdateFacing(directionX);
        UpdateAnimation();
        UpdateSquashStretch(dt);

        WasGrounded = IsGrounded;
        ClimbingOn = climbing ? lowest : null;
    }

    void DetermineState(float Direction)
    {
        if (climbing)
        {
            state = PlayerState.climb;
            wallSliding = false;
            return;
        }

        if (isDashing) { state = PlayerState.dash; wallSliding = false; return; }
        if (IsGrounded)
        {
            wallSliding = false;
            state = Direction == 0 ? PlayerState.idle : PlayerState.walk;
            return;
        }

        bool pressingLeft = IsTouchingWallLeft && Direction < 0;
        bool pressingRight = IsTouchingWallRight && Direction > 0;
        wallSliding = (pressingLeft || pressingRight) && Velocity.Y > 0;

        state = wallSliding ? PlayerState.wallSlide : Velocity.Y < 0 ? PlayerState.jump : PlayerState.fall;
    }

    void GroundMove(float direction, float accel, float dt)
    {
        Velocity.X += direction * accel * dt;
        Velocity.X -= Velocity.X * GroundDrag * dt;
    }

    void AirMove(float direction, float dt)
    {
        //old
        //if (wallJumpLockTimer > 0f && direction == lastWallDir) return;
        //if (direction != 0) Velocity.X = MoveToward(Velocity.X, direction * MaxAirSpeed, AirAcceleration * dt);

        if (wallJumpLockTimer > 0f && direction == lastWallDir) return;

        if (direction == 0)
        {
            Velocity.X = MoveToward(Velocity.X, 0f, AirFriction * dt);
            return;
        }

        bool turning = direction * Velocity.X < 0f;
        bool overMax = !turning && MathF.Abs(Velocity.X) > MaxAirSpeed;
        float rate = turning ? AirTurnAcceleration : overMax ? AirDrag : AirAcceleration;

        Velocity.X = MoveToward(Velocity.X, direction * MaxAirSpeed, rate * dt);
    }

    void ApplyGravity(float dt)
    {
        float gravityScale = MathF.Abs(Velocity.Y) < ApexThresHold ? ApexGravityMult : 1f;
        Velocity.Y += (Velocity.Y < 0 ? Gravity : FallGravity) * gravityScale * dt;
        Velocity.Y = Math.Min(Velocity.Y, MaxFallSpeed);
    }

    void TryJump()
    {
        if(jumpBufferTimer <= 0f) return;

        //if (wallSliding)
        //{
        //    int wallDir = IsTouchingWallLeft ? -1 : 1;
        //    Velocity.X = -wallDir * WallJumpForce.X;
        //    Velocity.Y = -WallJumpForce.Y;
        //    wallJumpLockTimer = WallJumpLockDuration;
        //    jumpBufferTimer = 0f;
        //    Engine.Audio.PlayOneShot("jump");
        //    return;
        //}

        if(wallCoyoteTimer > 0f && coyoteTimer <= 0f)
        {
            Velocity.X = -lastWallDir * WallJumpForce.X;
            Velocity.Y = -WallJumpForce.Y;
            wallJumpLockTimer = WallJumpLockDuration;
            wallCoyoteTimer = 0f;
            jumpBufferTimer = 0f;
            CurrentJumps = 0;
            CurrentJumps = Jumps;
            if (Graphic != null) Graphic.FlipX = lastWallDir > 0;
            Engine.Audio.PlayOneShot("jump");
            DashTimer = DashCoolDown;
            return;

        }

        if(coyoteTimer > 0f)
        {
            climbing = false;
            Velocity.Y = -JumpForce;
            coyoteTimer = 0f;
            jumpBufferTimer = 0f;
            Engine.Audio.PlayOneShot("jump");
        }
        else if(CurrentJumps > 0)
        {
            Velocity.Y = -AirJumpForce;
            CurrentJumps--;
            jumpBufferTimer = 0f;
            Engine.Audio.PlayOneShot("jump");
        }
    }

    void TryStartDash(float direction)
    {
        if (!Raylib.IsKeyPressed(Engine.Config.Dash) || isDashing || DashTimer > 0f) return;
        if(Graphic is not AnimatedSprite2D anim) return;

        isDashing = true;
        Program.camera.TriggerCameraShake(2.0f, 50, 0.25f);
        Engine.Audio.PlayOneShot("dash");
        anim.Play("dash");
    }

    void UpdateDash(float deltaTime)
    {
        if (isDashing && Graphic is AnimatedSprite2D anim && !anim.IsPlaying)
        {
            isDashing = false;
            DashTimer = DashCoolDown;
        }
        DashTimer = Math.Max(DashTimer - deltaTime, 0);
    }

    void UpdateFacing(float direction)
    {
        if (Graphic == null || direction == 0 || isDashing) return; //no flip mid dash
        Graphic.FlipX = direction < 0;
        Graphic.FlipY = Velocity.Y > 6.5f;
    }

    void UpdateAnimation()
    {
        if (Graphic is not AnimatedSprite2D anim) return;

        string clip = state switch
        {
            PlayerState.idle => "idle",
            PlayerState.walk => "walk",
            PlayerState.jump => "jump",
            PlayerState.dash => "dash",
            PlayerState.wallSlide => "slide",
            PlayerState.climb => "climb",
            PlayerState.fall => "fall",
            _ => "idle"
        };
        anim.Play(clip);
        anim.Paused = state == PlayerState.climb && Velocity.Y == 0f;
    }

    public void HandleDeath()
    {
        isDead = true;
        deathPos = new Vector2(Program.level.SpawnPoint.X - Program.player.Size.X / 2, Program.level.SpawnPoint.Y - Program.player.Size.Y / 2);
        deathVel = Vector2.Zero;
        Engine.Audio.PlayOneShot("death");
        health?.FullHeal();
    }

    public void HandleTakeDamage()
    {
        Program.camera.TriggerCameraShake(2.5f, 50, 0.36f);
        Engine.Audio.PlayOneShot("hurt");
    }

    //a math helper function to allow smooth acceleration
    static float MoveToward(float current, float target, float maxDelta)
    {
        if (MathF.Abs(target - current) <= maxDelta)
        {
            return target;
        }
        return current + MathF.Sign(target - current) * maxDelta;
    }

    static float Approach(float value, float target, float step) =>
        value < target ? MathF.Min(value + step, target) : MathF.Max(value - step, target);

    void UpdateSquashStretch(float dt)
    {
        //default; normal proportions
        Vector2 target = Vector2.One;

        //Landing squash betterrrrrr
        if(squashTimer > 0f)
        {
            squashTimer -= dt;
            target = new Vector2(1.0f, 1.0f);
        }
        else if(state == PlayerState.jump)
        {
            target = new Vector2(1.0f, 1.0f);
        }
        else if(state == PlayerState.fall)
        {
            target = new Vector2(1.0f, 1.0f);
        }

        VisualScale = Vector2.Lerp(VisualScale, target, Math.Clamp(24f * dt, 0f, 1f));
    }
}