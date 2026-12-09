using Mario.Game.Physics;
using System;
using Mario.Game.Animation;
using Mario.Game.Entities.Blocks;
using Mario.Game.Interfaces;
using Mario.Game.Interfaces.Player;
using Mario.Game.Entities.Players.PlayerStates;
using Mario.Game.Entities.Projectiles;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Mario.Game.Entities.Players;

public class Player : IPlayer
{
    private readonly PlayerAudio playerAudio;
    private const float InvincibleDuration = 1.5f;
    private const float DeathJumpSpeed = 500f;
    private const float FallOffScreenY = 1000f;
    private const float PullSpeed = 700f;
    private const float MaxPullTime = 0.75f;
    private const float ArriveDistance = 56f;
    private readonly IEntitySpawner spawner;
    private GrappleHook? grapple;
    private float pullTime;
    private readonly PlayerCollisionHandler collisionHandler;
    private readonly PlayerCombatHandler combatHandler;
    private readonly PlayerFlagpoleHandler flagpoleHandler;

    private readonly PlayerAppearance appearance;
    private PlayerBodyBase body;
    private Direction facingDirection = Direction.Right;
    private bool isSwimming;
    private float invincibleTimer;
    private bool isDying;

    public event Action WarpRequested;
    private bool isHoldingDown;


    public IPlayerBodyAction BodyAction => body;

    public IMarioPowerState MarioPowerState { get; private set; }
        = MarioPowerStateFactory.Create(MarioPower.Small);

    // Delegate Implementation of IPhysicsBody to body
    public Vector2 Position
    {
        get => body.Position;
        set => body.Position = value;
    }

    public Vector2 PendingAcceleration
    {
        get => body.PendingAcceleration;
        set => body.PendingAcceleration = value;
    }

    public float GravityScale
    {
        get {
            if (isDying)
                return 1f;

            if (IsPulling)
                return 0f;

            return flagpoleHandler.GravityScale(body.GravityScale);
        }
    }

    public float MaxFallSpeed
    {
        get {
            if (isDying)
                return float.PositiveInfinity;

            return flagpoleHandler.MaxFallSpeed(body.MaxFallSpeed);
        }
    }


    public event Action Died;
    public event Action FlagpoleReached;

    public Vector2 Velocity
    {
        get => body.Velocity;
        set => body.Velocity = value;
    }

    public bool IsOnGround
    {
        get => body.IsOnGround;
        set => body.IsOnGround = value;
    }

    public ICollider.BlockingModes BlockingMode => body.BlockingMode;
    public bool CollisionEnabled => !isDying;
    public Box Bounds => body.Bounds;
    private Vector2 Center => new(Bounds.X + Bounds.Width / 2f, Bounds.Y + Bounds.Height / 2f);
    private bool IsPulling => grapple != null && grapple.IsAttached;

    public Player(ISpriteFactory sprites, IEntitySpawner spawner, IGameAudio audio, Vector2 position)
    {
        this.spawner = spawner;
        playerAudio = new PlayerAudio(audio);
        appearance = new PlayerAppearance(sprites);
        body = new PlayerBody { Position = position };
        flagpoleHandler = new PlayerFlagpoleHandler(
            this,
            playerAudio,
            () => isDying,
            () => FlagpoleReached?.Invoke());
        combatHandler = new PlayerCombatHandler(spawner, playerAudio);
        collisionHandler = new PlayerCollisionHandler(
            this,
            playerAudio,
            () => isHoldingDown,
            flagpoleHandler,
            () => WarpRequested?.Invoke());
    }

    public void SetSwimming(bool swimming)
    {
        if (isSwimming == swimming)
            return;

        if (swimming)
            body = new SwimmingPlayerBody(body);
        else
            body = new PlayerBody(body);
        body.Velocity = Vector2.Zero;
        isSwimming = swimming;
        appearance.SetForm(MarioPowerState.Power, isSwimming);
    }

    public void SetPower(MarioPower power)
    {
        if (isDying)
            return;

        if (power == MarioPower.Dead)
        {
            StartDying();
            return;
        }

        if (power == MarioPowerState.Power)
            return;

        MarioPowerState = MarioPowerStateFactory.Create(power);
        appearance.SetForm(MarioPowerState.Power, isSwimming);
    }

    private void StartDying()
    {
        isDying = true;
        ReleaseGrapple();
        playerAudio.PlayDeath();
        appearance.ShowDeath();
        Velocity = new Vector2(0f, -DeathJumpSpeed);
        IsOnGround = false;
        invincibleTimer = 0f;
    }

    public void TakeDamage()
    {
        // Briefly invincible after a hit, so one enemy touch only counts once
        if (isDying || invincibleTimer > 0f)
            return;

        SetPower(MarioPowerState.TakeDamage());
        invincibleTimer = InvincibleDuration;
    }

    public void OnCollision(CollisionEvent collision)
        => collisionHandler.OnCollision(collision);

    public void Crouch()
    {
        isHoldingDown = true;
        if (MarioPowerState.CanCrouch)
            body.Crouch();
    }

    public void Attack()
    {
        combatHandler.RequestAttack();
    }

    public void FireGrapple(Vector2 target)
    {
        if (isDying || flagpoleHandler.IsSliding || (grapple != null && grapple.Active))
            return;

        Vector2 direction = target - Center;
        if (direction.LengthSquared() < 1f)
            return;

        grapple = new GrappleHook(this, Center, Vector2.Normalize(direction));
        spawner.Spawn(grapple);
    }

    private void UpdateGrapple(float deltaTime)
    {
        if (!IsPulling)
            return;

        pullTime += deltaTime;
        Vector2 toHook = grapple!.Center - Center;
        if (toHook.Length() <= ArriveDistance || pullTime >= MaxPullTime)
        {
            ReleaseGrapple();
            body.GrantAirJump();
            return;
        }

        Velocity = Vector2.Normalize(toHook) * PullSpeed;
        PendingAcceleration = Vector2.Zero;
    }

    private void ReleaseGrapple()
    {
        grapple?.Release();
        grapple = null;
        pullTime = 0f;
    }

    public void StartFlagpoleSlide(IBlock flagpole)
    {
        ReleaseGrapple();
        flagpoleHandler.Start(flagpole);
    }

    public void Update(GameTime gameTime)
    {
        body.UpdateBounds(MarioPowerState.Power);

        if (Position.Y > FallOffScreenY)
        {
            // Falling into a pit skips the death animation, so the death starts here
            if (!isDying)
            {
                playerAudio.PlayDeath();
            }

            Died?.Invoke();
            return;
        }

        if (isDying)
            return;

        if (flagpoleHandler.IsSliding)
            flagpoleHandler.Update();
        else
            body.Update(gameTime);

        float deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
        playerAudio.Update(deltaTime);
        if (!flagpoleHandler.IsSliding && body.JumpedThisFrame)
        {
            playerAudio.PlayJump(MarioPowerState.Power, isSwimming);
        }

        facingDirection = body.FacingDirection;
        UpdateGrapple(deltaTime);
        appearance.Update(gameTime);
        invincibleTimer = Math.Max(0f, invincibleTimer - deltaTime);
        collisionHandler.Update(deltaTime);

        if (combatHandler.Update(Position, facingDirection, MarioPowerState.CanShootFireball))
            appearance.PlayThrow();
    }

    public void UpdateAnimation(GameTime gameTime)
    {
        isHoldingDown = false;
        appearance.UpdateAnimation(gameTime, body, MarioPowerState.CanCrouch, isDying);
    }

    public void Draw(SpriteBatch spriteBatch) =>
        appearance.Draw(spriteBatch, body, facingDirection, invincibleTimer);
}