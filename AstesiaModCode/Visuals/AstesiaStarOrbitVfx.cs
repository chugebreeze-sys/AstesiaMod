using System.Runtime.CompilerServices;
using AstesiaMod.AstesiaModCode.Helpers;
using AstesiaMod.AstesiaModCode.Powers;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;

namespace AstesiaMod.AstesiaModCode.Visuals;

/// <summary>
/// High-visibility, zero-allocation 2.5D procedural CanvasItem VFX for Astesia's
/// 【星轨】(Star Orbit) celestial astrolabe ring and 【星轨脉冲】(Star Orbit Pulse)
/// shooting-star projectile & starburst impact.
///
/// Layering inside NCreatureVisuals (sibling draw order at ZIndex = 0, parent SceneContainer.ZIndex = -10):
/// - BackLayer  : Child index 0, ZIndex = 0 (behind Astesia's SpineSprite)
/// - SpineSprite: ZIndex = 0 (character body, shares sibling order with BackLayer/FrontLayer)
/// - FrontLayer : Last child, ZIndex = 0 (in front of Astesia's SpineSprite, stays within creature's own layer)
///
/// Strictly presentation-only; never touches gameplay state or RNG.
/// </summary>
public static class AstesiaStarOrbitVfx
{
    private const int MaxConcurrentProjectiles = 12;

    private static readonly ConditionalWeakTable<NCreatureVisuals, AstesiaStarOrbitRingController> ControllersByVisuals = new();
    private static readonly List<WeakReference<AstesiaStarOrbitRingController>> ActiveControllers = [];

    private static ulong _lastPulseTickMsec;
    private static int _burstSequenceCounter;
    private static int _activeProjectileCount;

    public static void AttachToCombatVisuals(NCreatureVisuals visualsNode)
    {
        if (visualsNode == null || !GodotObject.IsInstanceValid(visualsNode))
        {
            return;
        }

        if (ControllersByVisuals.TryGetValue(visualsNode, out _))
        {
            return;
        }

        AstesiaStarOrbitRingController controller = new(visualsNode);
        ControllersByVisuals.AddOrUpdate(visualsNode, controller);

        for (int i = ActiveControllers.Count - 1; i >= 0; i--)
        {
            if (!ActiveControllers[i].TryGetTarget(out AstesiaStarOrbitRingController? existing)
                || !existing.IsValid)
            {
                ActiveControllers.RemoveAt(i);
            }
        }
        ActiveControllers.Add(new WeakReference<AstesiaStarOrbitRingController>(controller));
    }

    public static void NotifyOrbitChanged(Creature? owner, bool spentBurst = false)
    {
        if (TestMode.IsOn || owner == null)
        {
            return;
        }

        AstesiaStarOrbitRingController? controller = FindController(owner);
        controller?.NotifyOrbitChanged(spentBurst);
    }

    public static void PlayOrbitWardPulse(Creature? owner, int orbitStacks)
    {
        if (TestMode.IsOn || owner == null || orbitStacks <= 0)
        {
            return;
        }

        AstesiaStarOrbitRingController? controller = FindController(owner);
        controller?.TriggerWardPulse(orbitStacks);
    }

    public static void PlayPulseStrike(Creature? owner, Creature? target, int orbitStacks)
    {
        if (TestMode.IsOn || owner == null || orbitStacks <= 0)
        {
            return;
        }

        AstesiaStarOrbitRingController? controller = FindController(owner);
        controller?.TriggerWardPulse(orbitStacks);

        if (target == null)
        {
            return;
        }

        NCombatRoom? room = NCombatRoom.Instance;
        if (room == null || !GodotObject.IsInstanceValid(room))
        {
            return;
        }

        Control? vfxContainer = room.CombatVfxContainer;
        if (vfxContainer == null || !GodotObject.IsInstanceValid(vfxContainer))
        {
            return;
        }

        NCreature? ownerNode = room.GetCreatureNode(owner);
        NCreature? targetNode = room.GetCreatureNodeIncludingDying(target);
        if (targetNode == null || !GodotObject.IsInstanceValid(targetNode))
        {
            return;
        }

        Vector2 startGlobalPos;
        Color primaryColor;
        Color secondaryColor;
        if (controller != null && controller.IsValid)
        {
            startGlobalPos = controller.ConsumeNextStarLaunchGlobalPosition(out primaryColor, out secondaryColor);
        }
        else if (ownerNode != null && GodotObject.IsInstanceValid(ownerNode))
        {
            startGlobalPos = ownerNode.VfxSpawnPosition + new Vector2(42f, -24f);
            primaryColor = new Color(1.0f, 0.88f, 0.45f, 1.0f);
            secondaryColor = new Color(0.45f, 0.82f, 1.0f, 1.0f);
        }
        else
        {
            return;
        }

        if (_activeProjectileCount >= MaxConcurrentProjectiles)
        {
            return;
        }

        ulong nowMsec = Time.GetTicksMsec();
        if (nowMsec - _lastPulseTickMsec <= 260)
        {
            _burstSequenceCounter++;
        }
        else
        {
            _burstSequenceCounter = 0;
        }
        _lastPulseTickMsec = nowMsec;

        int seq = _burstSequenceCounter;
        float delaySec = Math.Min(seq * 0.085f, 0.34f);
        float arcSign = (seq & 1) == 0 ? 1f : -0.65f;
        float arcMagnitude = 115f + (seq % 3) * 34f;
        bool isFullOrbit = AstesiaCombatHelper.IsFullOrbit(owner);

        _activeProjectileCount++;
        AstesiaStarProjectileNode projectile = new(
            startGlobalPos,
            targetNode,
            targetNode.VfxSpawnPosition,
            primaryColor,
            secondaryColor,
            isFullOrbit,
            delaySec,
            arcSign * arcMagnitude,
            seq);
        vfxContainer.AddChildSafely(projectile);
    }

    public static void PlayOverflowWave(Creature? owner, int orbitStacks)
    {
        if (TestMode.IsOn || owner?.CombatState == null)
        {
            return;
        }

        AstesiaStarOrbitRingController? controller = FindController(owner);
        controller?.TriggerWardPulse(orbitStacks, isOverflow: true);

        foreach (Creature enemy in owner.CombatState.HittableEnemies)
        {
            if (!enemy.IsDead)
            {
                PlayPulseStrike(owner, enemy, orbitStacks);
            }
        }
    }

    internal static void OnProjectileFreed()
    {
        if (_activeProjectileCount > 0)
        {
            _activeProjectileCount--;
        }
    }

    private static AstesiaStarOrbitRingController? FindController(Creature owner)
    {
        NCombatRoom? room = NCombatRoom.Instance;
        if (room != null && GodotObject.IsInstanceValid(room))
        {
            NCreature? creatureNode = room.GetCreatureNode(owner);
            if (creatureNode?.Visuals != null
                && GodotObject.IsInstanceValid(creatureNode.Visuals)
                && ControllersByVisuals.TryGetValue(creatureNode.Visuals, out AstesiaStarOrbitRingController? byVisuals)
                && byVisuals.IsValid)
            {
                byVisuals.BindOwnerCreature(creatureNode);
                return byVisuals;
            }
        }

        for (int i = ActiveControllers.Count - 1; i >= 0; i--)
        {
            if (!ActiveControllers[i].TryGetTarget(out AstesiaStarOrbitRingController? candidate)
                || !candidate.IsValid)
            {
                ActiveControllers.RemoveAt(i);
                continue;
            }

            if (candidate.MatchesCreature(owner))
            {
                return candidate;
            }
        }

        return null;
    }
}

/// <summary>
/// Manages the 2.5D split-depth Star Orbit astrolabe ring around Astesia in combat.
/// - BackLayer (child index 0, ZIndex = 0) renders the upper semicircle (pi .. 2*pi) BEHIND Astesia's SpineSprite.
/// - FrontLayer (last child, ZIndex = 0) renders the lower semicircle (0 .. pi) IN FRONT OF Astesia's SpineSprite.
/// Keeping all layers at ZIndex = 0 preserves NCombatRoom's per-creature sibling draw order in multiplayer.
/// </summary>
internal sealed class AstesiaStarOrbitRingController
{
    public const int MaxVisibleStars = 10;

    private static readonly Vector2 OrbitCenterOffset = new(0f, -152f);
    private const float PrimaryRadiusX = 156f;
    private const float PrimaryRadiusY = 58f;
    private const float PrimaryTiltRad = -0.20f; // ~ -11.5 deg
    private const float InnerRadiusX = 116f;
    private const float InnerRadiusY = 43f;
    private const float InnerTiltRad = 0.22f; // ~ +12.6 deg

    private readonly NCreatureVisuals _visualsNode;
    private readonly AstesiaOrbitCanvasLayer _backLayer;
    private readonly AstesiaOrbitCanvasLayer _frontLayer;
    private NCreature? _ownerCreatureNode;

    private readonly float[] _starLaunchBoost = new float[MaxVisibleStars];
    private int _nextLaunchStarIndex;

    private int _cachedStacks;
    private bool _cachedIsConjunction;
    private float _pollTimer;
    private float _timeSec;
    private float _orbitPhase;
    private float _innerPhase;
    private float _masterAlpha;
    private float _conjunctionBlend;
    private float _pulseFlash;
    private float _wardRippleProgress = 1f;
    private float _spentBurstProgress = 1f;

    private Color _currentPrimaryColor = new(1.00f, 0.88f, 0.45f, 1.0f);
    private Color _currentSecondaryColor = new(0.45f, 0.82f, 1.00f, 1.0f);
    private Color _targetPrimaryColor = new(1.00f, 0.88f, 0.45f, 1.0f);
    private Color _targetSecondaryColor = new(0.45f, 0.82f, 1.00f, 1.0f);

    public bool IsValid =>
        GodotObject.IsInstanceValid(_visualsNode)
        && GodotObject.IsInstanceValid(_backLayer)
        && GodotObject.IsInstanceValid(_frontLayer);

    public AstesiaStarOrbitRingController(NCreatureVisuals visualsNode)
    {
        _visualsNode = visualsNode;

        _backLayer = new AstesiaOrbitCanvasLayer(this, isFrontLayer: false)
        {
            Name = "AstesiaOrbitBackVfx",
            Position = OrbitCenterOffset,
            ZIndex = 0,
            Visible = false
        };

        _frontLayer = new AstesiaOrbitCanvasLayer(this, isFrontLayer: true)
        {
            Name = "AstesiaOrbitFrontVfx",
            Position = OrbitCenterOffset,
            ZIndex = 0,
            Visible = false
        };

        _visualsNode.AddChild(_backLayer);
        _visualsNode.MoveChild(_backLayer, 0);
        _visualsNode.AddChild(_frontLayer);
    }

    public void BindOwnerCreature(NCreature creatureNode)
    {
        _ownerCreatureNode = creatureNode;
    }

    public bool MatchesCreature(Creature creature)
    {
        NCreature? owner = ResolveOwnerCreatureNode();
        return owner != null && GodotObject.IsInstanceValid(owner) && owner.Entity == creature;
    }

    public void NotifyOrbitChanged(bool spentBurst)
    {
        RefreshSnapshotFromEntity();
        if (spentBurst)
        {
            _spentBurstProgress = 0f;
            _pulseFlash = Math.Max(_pulseFlash, 1.0f);
        }
    }

    public void TriggerWardPulse(int orbitStacks, bool isOverflow = false)
    {
        if (orbitStacks > 0 && _cachedStacks < orbitStacks)
        {
            _cachedStacks = orbitStacks;
        }
        RefreshSnapshotFromEntity();
        _pulseFlash = isOverflow ? 1.35f : 1.1f;
        _wardRippleProgress = 0f;
        EnsureLayersVisible();
    }

    public Vector2 ConsumeNextStarLaunchGlobalPosition(out Color primaryColor, out Color secondaryColor)
    {
        RefreshSnapshotFromEntity();
        EnsureLayersVisible();

        int visibleStars = Math.Clamp(_cachedStacks, 1, MaxVisibleStars);
        int starIdx = _nextLaunchStarIndex % visibleStars;
        _nextLaunchStarIndex = (starIdx + 1) % visibleStars;
        _starLaunchBoost[starIdx] = 1.25f;
        _pulseFlash = Math.Max(_pulseFlash, 1.0f);

        primaryColor = _currentPrimaryColor;
        secondaryColor = _currentSecondaryColor;
        float angle = GetStarAngle(starIdx, visibleStars);
        Vector2 localPos = EvaluateTiltedEllipse(angle, PrimaryRadiusX, PrimaryRadiusY, PrimaryTiltRad);
        return _frontLayer.ToGlobal(localPos);
    }

    internal void StepSimulation(float dt)
    {
        if (!IsValid)
        {
            return;
        }

        _pollTimer -= dt;
        if (_pollTimer <= 0f)
        {
            _pollTimer = 0.08f;
            RefreshSnapshotFromEntity();
        }

        bool hasActiveVisuals = _cachedStacks > 0
            || _masterAlpha > 0.004f
            || _wardRippleProgress < 1f
            || _spentBurstProgress < 1f;

        if (!hasActiveVisuals)
        {
            if (_backLayer.Visible || _frontLayer.Visible)
            {
                _backLayer.Visible = false;
                _frontLayer.Visible = false;
            }
            return;
        }

        EnsureLayersVisible();

        float targetAlpha = _cachedStacks > 0 ? 1f : 0f;
        float alphaSpeed = _cachedStacks > 0 ? 6.5f : 4.2f;
        _masterAlpha = Mathf.MoveToward(_masterAlpha, targetAlpha, dt * alphaSpeed);

        float targetConjunction = (_cachedStacks >= AstesiaCombatHelper.BaseMaxStarOrbit || _cachedIsConjunction) ? 1f : 0f;
        _conjunctionBlend = Mathf.MoveToward(_conjunctionBlend, targetConjunction, dt * 3.8f);

        _currentPrimaryColor = _currentPrimaryColor.Lerp(_targetPrimaryColor, Math.Min(1f, dt * 6f));
        _currentSecondaryColor = _currentSecondaryColor.Lerp(_targetSecondaryColor, Math.Min(1f, dt * 6f));

        float speedMult = 1.0f + Math.Min(_cachedStacks, 7) * 0.10f + _pulseFlash * 0.65f;
        _timeSec += dt;
        _orbitPhase = (_orbitPhase + dt * 1.05f * speedMult) % MathF.Tau;
        _innerPhase = (_innerPhase - dt * 1.45f * speedMult) % MathF.Tau;

        if (_pulseFlash > 0f)
        {
            _pulseFlash = Math.Max(0f, _pulseFlash - dt * 2.2f);
        }

        if (_wardRippleProgress < 1f)
        {
            _wardRippleProgress = Math.Min(1f, _wardRippleProgress + dt * 2.0f);
        }

        if (_spentBurstProgress < 1f)
        {
            _spentBurstProgress = Math.Min(1f, _spentBurstProgress + dt * 1.9f);
        }

        for (int i = 0; i < MaxVisibleStars; i++)
        {
            if (_starLaunchBoost[i] > 0f)
            {
                _starLaunchBoost[i] = Math.Max(0f, _starLaunchBoost[i] - dt * 2.2f);
            }
        }

        _backLayer.QueueRedraw();
        _frontLayer.QueueRedraw();
    }

    internal void DrawHalfLayer(
        AstesiaOrbitCanvasLayer canvas,
        bool isFrontLayer,
        Vector2[] arcBuf,
        Vector2[] trailBuf,
        Vector2[] starPoly)
    {
        if (_masterAlpha <= 0.004f && _wardRippleProgress >= 1f && _spentBurstProgress >= 1f)
        {
            return;
        }

        float startAngle = isFrontLayer ? 0f : MathF.PI;
        float endAngle = isFrontLayer ? MathF.PI : MathF.Tau;
        float halfAlphaScale = isFrontLayer ? _masterAlpha * 1.0f : _masterAlpha * 0.86f;
        float halfWidthScale = isFrontLayer ? 1.05f : 0.90f;

        if (_masterAlpha > 0.01f)
        {
            // 1. Primary tilted astrolabe orbit semicircle (back half behind character, front half in front)
            DrawOrbitHalfArc(
                canvas,
                arcBuf,
                startAngle,
                endAngle,
                PrimaryRadiusX,
                PrimaryRadiusY,
                PrimaryTiltRad,
                halfAlphaScale,
                halfWidthScale);

            // 2. Full-Orbit Conjunction (5+ stacks) counter-rotating inner astrolabe semicircle
            if (_conjunctionBlend > 0.01f)
            {
                float conjAlpha = halfAlphaScale * _conjunctionBlend;
                PopulateEllipseArc(arcBuf, startAngle, endAngle, InnerRadiusX, InnerRadiusY, InnerTiltRad);

                Color innerHalo = _currentSecondaryColor with { A = conjAlpha * 0.38f };
                Color innerGold = _currentPrimaryColor with { A = conjAlpha * 0.84f };
                Color innerCore = new Color(1f, 0.98f, 0.92f, conjAlpha * 0.94f);

                canvas.DrawPolyline(arcBuf, innerHalo, 8.5f * halfWidthScale, antialiased: true);
                canvas.DrawPolyline(arcBuf, innerGold, 3.6f * halfWidthScale, antialiased: true);
                canvas.DrawPolyline(arcBuf, innerCore, 1.6f * halfWidthScale, antialiased: true);

                // 4 rotating astrolabe compass stars on the inner conjunction ring
                for (int k = 0; k < 4; k++)
                {
                    float tickAngle = _innerPhase + k * (MathF.Tau * 0.25f);
                    bool tickInFront = MathF.Sin(tickAngle) >= 0f;
                    if (tickInFront != isFrontLayer)
                    {
                        continue;
                    }

                    Vector2 tickPos = EvaluateTiltedEllipse(tickAngle, InnerRadiusX, InnerRadiusY, InnerTiltRad);
                    AstesiaStarShapeHelper.DrawFourPointStar(
                        canvas,
                        starPoly,
                        tickPos,
                        outerRadius: 9.2f * halfWidthScale,
                        innerRadius: 2.6f * halfWidthScale,
                        rotationRad: -_timeSec * 1.4f + k * 0.785f,
                        color: _currentPrimaryColor.Lerp(Colors.White, 0.4f) with { A = conjAlpha * 0.95f });
                }
            }

            // 3. 12 Astrolabe degree tick marks split by front/back semicircle
            for (int degIdx = 0; degIdx < 12; degIdx++)
            {
                float tickA = degIdx * (MathF.Tau / 12f) + _orbitPhase * 0.25f;
                float sinTick = MathF.Sin(tickA);
                bool tickInFront = sinTick >= 0f;
                if (tickInFront != isFrontLayer)
                {
                    continue;
                }

                float depth01 = (sinTick + 1f) * 0.5f;
                float tickAlpha = _masterAlpha * (0.60f + 0.35f * depth01);
                Vector2 pInner = EvaluateTiltedEllipse(tickA, PrimaryRadiusX * 0.95f, PrimaryRadiusY * 0.95f, PrimaryTiltRad);
                Vector2 pOuter = EvaluateTiltedEllipse(tickA, PrimaryRadiusX * 1.05f, PrimaryRadiusY * 1.05f, PrimaryTiltRad);
                canvas.DrawLine(pInner, pOuter, _currentPrimaryColor.Lerp(Colors.White, 0.35f) with { A = tickAlpha }, 2.1f, antialiased: true);
            }

            // 4. Orbiting Star Motes (1 .. MaxVisibleStars) on this half of the ring
            int visibleStars = Math.Clamp(_cachedStacks, 0, MaxVisibleStars);
            for (int i = 0; i < visibleStars; i++)
            {
                float angle = GetStarAngle(i, visibleStars);
                float sinA = MathF.Sin(angle);
                bool starInFront = sinA >= 0f;
                if (starInFront != isFrontLayer)
                {
                    continue;
                }

                DrawOrbitingStarMote(canvas, trailBuf, starPoly, i, angle, sinA);
            }
        }

        // 5. Starlight Ward Ripple (split across back/front layer so back arc stays behind character)
        if (_wardRippleProgress < 1f)
        {
            float p = _wardRippleProgress;
            float ease = 1f - (1f - p) * (1f - p);
            float fade = 1f - p;
            float rx = PrimaryRadiusX * (0.90f + ease * 0.45f);
            float ry = PrimaryRadiusY * (0.90f + ease * 0.55f);
            PopulateEllipseArc(arcBuf, startAngle, endAngle, rx, ry, PrimaryTiltRad);

            Color wardGlow = _currentSecondaryColor with { A = fade * 0.52f };
            Color wardCore = _currentPrimaryColor.Lerp(Colors.White, 0.55f) with { A = fade * 0.95f };
            canvas.DrawPolyline(arcBuf, wardGlow, (10.0f * fade + 2.0f) * halfWidthScale, antialiased: true);
            canvas.DrawPolyline(arcBuf, wardCore, (3.8f * fade + 1.2f) * halfWidthScale, antialiased: true);
        }

        // 6. Orbit Spent Release Burst (split across back/front layer)
        if (_spentBurstProgress < 1f)
        {
            float p = _spentBurstProgress;
            float ease = 1f - (1f - p) * (1f - p);
            float fade = 1f - p;
            float rx = PrimaryRadiusX * (0.95f + ease * 0.65f);
            float ry = PrimaryRadiusY * (0.95f + ease * 0.65f);
            PopulateEllipseArc(arcBuf, startAngle, endAngle, rx, ry, -PrimaryTiltRad);
            Color burstCol = new Color(1.0f, 0.92f, 0.58f, fade * 0.90f);
            canvas.DrawPolyline(arcBuf, burstCol, (6.0f * fade + 1.5f) * halfWidthScale, antialiased: true);
        }
    }

    private void DrawOrbitHalfArc(
        AstesiaOrbitCanvasLayer canvas,
        Vector2[] arcBuf,
        float startAngle,
        float endAngle,
        float rx,
        float ry,
        float tiltRad,
        float alphaScale,
        float widthScale)
    {
        PopulateEllipseArc(arcBuf, startAngle, endAngle, rx, ry, tiltRad);

        float boost = _conjunctionBlend * 0.15f + _pulseFlash * 0.25f;
        Color outerAura = _currentSecondaryColor with
        {
            A = Math.Min(1f, alphaScale * (0.42f + boost))
        };
        Color midRing = _currentPrimaryColor with
        {
            A = Math.Min(1f, alphaScale * (0.86f + boost))
        };
        Color brightCore = _currentPrimaryColor.Lerp(Colors.White, 0.62f) with
        {
            A = Math.Min(1f, alphaScale * 0.98f)
        };

        canvas.DrawPolyline(arcBuf, outerAura, 11.5f * widthScale, antialiased: true);
        canvas.DrawPolyline(arcBuf, midRing, 4.8f * widthScale, antialiased: true);
        canvas.DrawPolyline(arcBuf, brightCore, 2.1f * widthScale, antialiased: true);
    }

    private void DrawOrbitingStarMote(
        AstesiaOrbitCanvasLayer canvas,
        Vector2[] trailBuf,
        Vector2[] starPoly,
        int starIndex,
        float angle,
        float sinA)
    {
        float depth01 = (sinA + 1f) * 0.5f; // 0 at backmost, 1 at frontmost
        float launchBoost = _starLaunchBoost[starIndex];
        float pulseScale = 1f + 0.12f * MathF.Sin(_timeSec * 4.5f + starIndex * 1.3f) + launchBoost * 0.65f + _pulseFlash * 0.20f;
        float perspectiveScale = (0.84f + 0.32f * depth01) * pulseScale;
        float starAlpha = Math.Min(1f, _masterAlpha * (0.86f + 0.14f * depth01));

        // 1. Thick glowing comet tail along the orbit ring behind each star
        float trailSpan = 0.44f + _conjunctionBlend * 0.14f;
        for (int t = 0; t < trailBuf.Length; t++)
        {
            float frac = t / (float)(trailBuf.Length - 1);
            float trailAngle = angle - frac * trailSpan;
            trailBuf[t] = EvaluateTiltedEllipse(trailAngle, PrimaryRadiusX, PrimaryRadiusY, PrimaryTiltRad);
        }

        Color trailGlow = _currentSecondaryColor with
        {
            A = starAlpha * (0.48f + launchBoost * 0.30f)
        };
        Color trailCore = _currentPrimaryColor.Lerp(Colors.White, 0.45f) with
        {
            A = starAlpha * (0.85f + launchBoost * 0.15f)
        };
        canvas.DrawPolyline(trailBuf, trailGlow, 7.2f * perspectiveScale, antialiased: true);
        canvas.DrawPolyline(trailBuf, trailCore, 3.2f * perspectiveScale, antialiased: true);

        // 2. Dual halo + 8-point celestial star (Primary 4-point + Diagonal 4-point) + pure white-gold core
        Vector2 starPos = trailBuf[0];
        canvas.DrawCircle(starPos, 19.5f * perspectiveScale, _currentSecondaryColor with { A = starAlpha * 0.36f });
        canvas.DrawCircle(starPos, 11.0f * perspectiveScale, _currentPrimaryColor with { A = starAlpha * 0.62f });

        float rot = _timeSec * 1.1f + starIndex * 0.785f;
        AstesiaStarShapeHelper.DrawFourPointStar(
            canvas,
            starPoly,
            starPos,
            outerRadius: 11.5f * perspectiveScale,
            innerRadius: 3.2f * perspectiveScale,
            rotationRad: rot + MathF.PI * 0.25f,
            color: _currentSecondaryColor.Lerp(Colors.White, 0.55f) with { A = starAlpha * 0.92f });

        AstesiaStarShapeHelper.DrawFourPointStar(
            canvas,
            starPoly,
            starPos,
            outerRadius: 18.5f * perspectiveScale,
            innerRadius: 4.6f * perspectiveScale,
            rotationRad: rot,
            color: _currentPrimaryColor.Lerp(Colors.White, 0.40f + launchBoost * 0.40f) with { A = starAlpha });

        canvas.DrawCircle(starPos, 4.4f * perspectiveScale, new Color(1f, 0.99f, 0.95f, starAlpha));
    }

    private float GetStarAngle(int index, int totalStars)
    {
        return _orbitPhase + index * (MathF.Tau / Math.Max(1, totalStars));
    }

    private void EnsureLayersVisible()
    {
        if (!_backLayer.Visible)
        {
            _backLayer.Visible = true;
        }
        if (!_frontLayer.Visible)
        {
            _frontLayer.Visible = true;
        }
    }

    private NCreature? ResolveOwnerCreatureNode()
    {
        if (_ownerCreatureNode != null && GodotObject.IsInstanceValid(_ownerCreatureNode))
        {
            return _ownerCreatureNode;
        }

        if (!GodotObject.IsInstanceValid(_visualsNode))
        {
            return null;
        }

        Node? cur = _visualsNode.GetParent();
        while (cur != null)
        {
            if (cur is NCreature creatureNode)
            {
                _ownerCreatureNode = creatureNode;
                return creatureNode;
            }
            cur = cur.GetParent();
        }

        return null;
    }

    private void RefreshSnapshotFromEntity()
    {
        NCreature? creatureNode = ResolveOwnerCreatureNode();
        Creature? entity = creatureNode?.Entity;
        if (entity == null || entity.IsDead || entity.CombatState == null)
        {
            _cachedStacks = 0;
            _cachedIsConjunction = false;
            return;
        }

        _cachedStacks = entity.GetPowerAmount<StarOrbitPower>();
        _cachedIsConjunction = AstesiaCombatHelper.IsFullOrbit(entity);

        // Harmonize orbit accent palette with currently active Four Constellation Sign
        if (entity.HasPower<PolarisSignPower>())
        {
            _targetPrimaryColor = new Color(1.00f, 0.95f, 0.55f, 1f);
            _targetSecondaryColor = new Color(0.45f, 0.95f, 1.00f, 1f);
        }
        else if (entity.HasPower<TaurusSignPower>())
        {
            _targetPrimaryColor = new Color(1.00f, 0.82f, 0.32f, 1f);
            _targetSecondaryColor = new Color(1.00f, 0.93f, 0.62f, 1f);
        }
        else if (entity.HasPower<CygnusSignPower>())
        {
            _targetPrimaryColor = new Color(0.52f, 0.95f, 1.00f, 1f);
            _targetSecondaryColor = new Color(0.82f, 0.98f, 1.00f, 1f);
        }
        else if (entity.HasPower<DracoSignPower>())
        {
            _targetPrimaryColor = new Color(1.00f, 0.54f, 0.66f, 1f);
            _targetSecondaryColor = new Color(1.00f, 0.82f, 0.42f, 1f);
        }
        else
        {
            _targetPrimaryColor = new Color(1.00f, 0.88f, 0.45f, 1f);
            _targetSecondaryColor = new Color(0.45f, 0.82f, 1.00f, 1f);
        }
    }

    private static Vector2 EvaluateTiltedEllipse(float angleRad, float rx, float ry, float tiltRad)
    {
        float x = MathF.Cos(angleRad) * rx;
        float y = MathF.Sin(angleRad) * ry;
        float cosT = MathF.Cos(tiltRad);
        float sinT = MathF.Sin(tiltRad);
        return new Vector2(x * cosT - y * sinT, x * sinT + y * cosT);
    }

    private static void PopulateEllipseArc(
        Vector2[] buffer,
        float startAngle,
        float endAngle,
        float rx,
        float ry,
        float tiltRad)
    {
        int count = buffer.Length;
        float step = (endAngle - startAngle) / (count - 1);
        float cosT = MathF.Cos(tiltRad);
        float sinT = MathF.Sin(tiltRad);

        for (int i = 0; i < count; i++)
        {
            float a = startAngle + i * step;
            float x = MathF.Cos(a) * rx;
            float y = MathF.Sin(a) * ry;
            buffer[i] = new Vector2(x * cosT - y * sinT, x * sinT + y * cosT);
        }
    }
}

/// <summary>
/// Single semicircle CanvasItem layer (BackLayer at index 0 behind SpineSprite, FrontLayer at last index in front, both ZIndex=0)
/// with pre-allocated vertex buffers for zero-allocation custom drawing.
/// </summary>
internal sealed partial class AstesiaOrbitCanvasLayer : Node2D
{
    private readonly AstesiaStarOrbitRingController? _controller;
    private readonly bool _isFrontLayer;
    private readonly Vector2[] _arcBuffer = new Vector2[25];
    private readonly Vector2[] _trailBuffer = new Vector2[8];
    private readonly Vector2[] _starPolygon = new Vector2[8];

    public AstesiaOrbitCanvasLayer()
    {
    }

    public AstesiaOrbitCanvasLayer(AstesiaStarOrbitRingController controller, bool isFrontLayer)
    {
        _controller = controller;
        _isFrontLayer = isFrontLayer;
    }

    public override void _Process(double delta)
    {
        if (_isFrontLayer)
        {
            _controller?.StepSimulation((float)delta);
        }
    }

    public override void _Draw()
    {
        _controller?.DrawHalfLayer(this, _isFrontLayer, _arcBuffer, _trailBuffer, _starPolygon);
    }
}

/// <summary>
/// Slower, high-contrast shooting-star projectile + starburst impact node for 【星轨脉冲】.
/// First flares on the orbit ring (0.07s), then flies along a high Bezier arc over 0.45s
/// with a 3-layer glowing comet tail, and detonates into an 8-point starburst over 0.35s.
/// </summary>
internal sealed partial class AstesiaStarProjectileNode : Node2D
{
    private const float ChargeDurationSec = 0.07f;
    private const float FlightDurationSec = 0.45f;
    private const float ImpactDurationSec = 0.35f;

    private readonly Vector2 _startGlobalPos;
    private readonly WeakReference<NCreature>? _targetNodeRef;
    private Vector2 _endGlobalPos;
    private Vector2 _controlGlobalPos;
    private readonly Color _primaryColor;
    private readonly Color _secondaryColor;
    private readonly bool _isFullOrbit;
    private readonly float _arcOffset;
    private readonly int _sequenceIndex;

    private readonly Vector2[] _trailPoints = new Vector2[14];
    private readonly Vector2[] _starPolygon = new Vector2[8];
    private int _trailCount;

    private float _delayRemaining;
    private float _elapsed;
    private bool _inImpactPhase;
    private bool _freedCounted;
    private Vector2 _currentLocalHead;
    private float _headAngleRad;

    public AstesiaStarProjectileNode()
    {
    }

    public AstesiaStarProjectileNode(
        Vector2 startGlobalPos,
        NCreature targetNode,
        Vector2 fallbackTargetGlobalPos,
        Color primaryColor,
        Color secondaryColor,
        bool isFullOrbit,
        float delaySec,
        float arcOffset,
        int sequenceIndex)
    {
        Name = "AstesiaStarPulseProjectile";
        ZIndex = 20;
        _startGlobalPos = startGlobalPos;
        _targetNodeRef = new WeakReference<NCreature>(targetNode);
        _endGlobalPos = fallbackTargetGlobalPos;
        _primaryColor = primaryColor;
        _secondaryColor = secondaryColor;
        _isFullOrbit = isFullOrbit;
        _delayRemaining = delaySec;
        _arcOffset = arcOffset;
        _sequenceIndex = sequenceIndex;
        RecomputeControlPoint();
    }

    public override void _ExitTree()
    {
        if (!_freedCounted)
        {
            _freedCounted = true;
            AstesiaStarOrbitVfx.OnProjectileFreed();
        }
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        if (_delayRemaining > 0f)
        {
            _delayRemaining -= dt;
            return;
        }

        if (_targetNodeRef != null
            && _targetNodeRef.TryGetTarget(out NCreature? targetNode)
            && GodotObject.IsInstanceValid(targetNode))
        {
            _endGlobalPos = targetNode.VfxSpawnPosition;
            RecomputeControlPoint();
        }

        _elapsed += dt;

        if (!_inImpactPhase)
        {
            if (_elapsed <= ChargeDurationSec)
            {
                _currentLocalHead = ToLocal(_startGlobalPos);
                _headAngleRad = (_controlGlobalPos - _startGlobalPos).Angle();
                if (_trailCount == 0)
                {
                    PushTrailPoint(_currentLocalHead);
                }
            }
            else
            {
                float flightElapsed = _elapsed - ChargeDurationSec;
                float tRaw = Math.Clamp(flightElapsed / FlightDurationSec, 0f, 1f);
                float t = tRaw * tRaw * (3f - 2f * tRaw);

                Vector2 prevPos = _trailCount > 0 ? _trailPoints[0] : ToLocal(_startGlobalPos);
                Vector2 globalPos = EvaluateQuadraticBezier(_startGlobalPos, _controlGlobalPos, _endGlobalPos, t);
                _currentLocalHead = ToLocal(globalPos);

                Vector2 vel = _currentLocalHead - prevPos;
                if (vel.LengthSquared() > 0.01f)
                {
                    _headAngleRad = vel.Angle();
                }

                PushTrailPoint(_currentLocalHead);

                if (tRaw >= 1f)
                {
                    _inImpactPhase = true;
                    _elapsed = 0f;
                }
            }
        }
        else if (_elapsed >= ImpactDurationSec)
        {
            if (!_freedCounted)
            {
                _freedCounted = true;
                AstesiaStarOrbitVfx.OnProjectileFreed();
            }
            QueueFree();
            return;
        }

        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_delayRemaining > 0f)
        {
            return;
        }

        if (!_inImpactPhase)
        {
            DrawFlightPhase();
        }
        else
        {
            DrawImpactPhase();
        }
    }

    private void DrawFlightPhase()
    {
        float scale = _isFullOrbit ? 1.26f : 1.08f;

        // 1. 3-Layer High-Contrast Comet Ribbon Trail
        for (int i = 0; i < _trailCount - 1; i++)
        {
            float frac = 1f - i / (float)_trailPoints.Length;
            Vector2 a = _trailPoints[i];
            Vector2 b = _trailPoints[i + 1];

            Color outerCol = _secondaryColor with { A = frac * 0.52f };
            Color midCol = _primaryColor with { A = frac * 0.92f };
            Color coreCol = new Color(1f, 0.99f, 0.95f, frac * 0.98f);

            DrawLine(a, b, outerCol, (22.0f * frac + 4.0f) * scale, antialiased: true);
            DrawLine(a, b, midCol, (11.5f * frac + 2.2f) * scale, antialiased: true);
            DrawLine(a, b, coreCol, (4.8f * frac + 1.0f) * scale, antialiased: true);

            if ((i & 1) == 1 && i < _trailCount - 2)
            {
                float glintRadius = (9.5f * frac + 2.5f) * scale;
                AstesiaStarShapeHelper.DrawFourPointStar(
                    this,
                    _starPolygon,
                    a,
                    outerRadius: glintRadius,
                    innerRadius: glintRadius * 0.28f,
                    rotationRad: _elapsed * 5f + i * 0.7f,
                    color: _primaryColor.Lerp(Colors.White, 0.55f) with { A = frac * 0.85f });
            }
        }

        // 2. Launch charge flare ring when detaching from the Star Orbit
        if (_elapsed <= ChargeDurationSec * 1.4f)
        {
            float chargeP = Math.Clamp(_elapsed / (ChargeDurationSec * 1.4f), 0f, 1f);
            float chargeFade = 1f - chargeP;
            DrawArc(
                _currentLocalHead,
                (14f + chargeP * 28f) * scale,
                0f,
                MathF.Tau,
                20,
                _primaryColor.Lerp(Colors.White, 0.5f) with { A = chargeFade * 0.9f },
                3.5f * chargeFade * scale,
                antialiased: true);
        }

        // 3. Large Multi-Layered Shooting Star Head
        DrawCircle(_currentLocalHead, 28f * scale, _secondaryColor with { A = 0.36f });
        DrawCircle(_currentLocalHead, 16f * scale, _primaryColor with { A = 0.65f });

        AstesiaStarShapeHelper.DrawFourPointStar(
            this,
            _starPolygon,
            _currentLocalHead,
            outerRadius: 21f * scale,
            innerRadius: 4.8f * scale,
            rotationRad: _headAngleRad + MathF.PI * 0.25f,
            color: _secondaryColor.Lerp(Colors.White, 0.55f) with { A = 0.95f });

        AstesiaStarShapeHelper.DrawElongatedStar(
            this,
            _starPolygon,
            _currentLocalHead,
            forwardRadius: 34f * scale,
            sideRadius: 22f * scale,
            innerRadius: 6.2f * scale,
            rotationRad: _headAngleRad,
            color: _primaryColor.Lerp(Colors.White, 0.42f));

        DrawCircle(_currentLocalHead, 7.2f * scale, new Color(1f, 0.99f, 0.96f, 1.0f));
    }

    private void DrawImpactPhase()
    {
        float p = Math.Clamp(_elapsed / ImpactDurationSec, 0f, 1f);
        float easeOut = 1f - (1f - p) * (1f - p);
        float fade = 1f - p;
        if (fade <= 0.02f)
        {
            return;
        }

        float scale = _isFullOrbit ? 1.28f : 1.08f;
        Vector2 center = ToLocal(_endGlobalPos);

        if (p < 0.65f && _trailCount >= 2)
        {
            float trailFade = (0.65f - p) / 0.65f;
            for (int i = 0; i < _trailCount - 1; i++)
            {
                float frac = (1f - i / (float)_trailPoints.Length) * trailFade;
                DrawLine(_trailPoints[i], _trailPoints[i + 1], _secondaryColor with { A = frac * 0.45f }, 14.0f * frac * scale, antialiased: true);
                DrawLine(_trailPoints[i], _trailPoints[i + 1], _primaryColor.Lerp(Colors.White, 0.4f) with { A = frac * 0.85f }, 6.5f * frac * scale, antialiased: true);
            }
        }

        // 1. Dual Expanding Astrolabe Shockwave Rings
        float outerRingRadius = (22f + easeOut * 92f) * scale;
        float innerRingRadius = (12f + easeOut * 56f) * scale;

        Color outerGlowCol = _secondaryColor with { A = fade * 0.55f };
        Color outerCoreCol = _primaryColor.Lerp(Colors.White, 0.45f) with { A = fade * 0.95f };
        DrawArc(center, outerRingRadius, 0f, MathF.Tau, 32, outerGlowCol, (11.0f * fade + 2.0f) * scale, antialiased: true);
        DrawArc(center, outerRingRadius, 0f, MathF.Tau, 32, outerCoreCol, (4.2f * fade + 1.2f) * scale, antialiased: true);

        Color innerRingCol = new Color(0.82f, 0.96f, 1.0f, fade * 0.85f);
        DrawArc(center, innerRingRadius, 0f, MathF.Tau, 24, innerRingCol, (3.0f * fade + 0.8f) * scale, antialiased: true);

        // 2. Giant 8-Point Celestial Starburst Flare
        DrawCircle(center, 46f * fade * scale, _secondaryColor with { A = fade * 0.35f });

        float burstRadius = (64f * (1f - 0.30f * p) + 18f) * scale;
        float burstInner = 8.0f * fade * scale;
        float rot = _sequenceIndex * 0.45f + p * 0.75f;

        AstesiaStarShapeHelper.DrawFourPointStar(
            this,
            _starPolygon,
            center,
            burstRadius * 0.72f,
            burstInner * 0.8f,
            rot + MathF.PI * 0.25f,
            _secondaryColor.Lerp(Colors.White, 0.5f) with { A = fade * 0.92f });

        AstesiaStarShapeHelper.DrawFourPointStar(
            this,
            _starPolygon,
            center,
            burstRadius,
            burstInner,
            rot,
            _primaryColor.Lerp(Colors.White, 0.55f) with { A = fade * 0.98f });

        // 3. 8 Radial Shooting Starlight Shards with Star Tips
        const int sparkCount = 8;
        float baseAngle = _sequenceIndex * 0.48f;
        for (int i = 0; i < sparkCount; i++)
        {
            float angle = baseAngle + i * (MathF.Tau / sparkCount);
            Vector2 dir = new(MathF.Cos(angle), MathF.Sin(angle));
            float innerDist = (14f + easeOut * 36f) * scale;
            float outerDist = (34f + easeOut * 84f) * scale;
            Vector2 tipPos = center + dir * outerDist;
            Color sparkCol = (i & 1) == 0
                ? _primaryColor.Lerp(Colors.White, 0.4f) with { A = fade * 0.96f }
                : _secondaryColor.Lerp(Colors.White, 0.5f) with { A = fade * 0.92f };

            DrawLine(center + dir * innerDist, tipPos, sparkCol, (4.2f * fade + 1.0f) * scale, antialiased: true);

            AstesiaStarShapeHelper.DrawFourPointStar(
                this,
                _starPolygon,
                tipPos,
                8.5f * fade * scale,
                2.4f * fade * scale,
                angle,
                sparkCol);
        }

        // 4. White-Hot Impact Core
        DrawCircle(center, 18f * fade * scale, new Color(1f, 0.99f, 0.94f, fade * 0.98f));
    }

    private void PushTrailPoint(Vector2 localPos)
    {
        if (_trailCount < _trailPoints.Length)
        {
            _trailCount++;
        }
        for (int i = _trailCount - 1; i > 0; i--)
        {
            _trailPoints[i] = _trailPoints[i - 1];
        }
        _trailPoints[0] = localPos;
    }

    private void RecomputeControlPoint()
    {
        Vector2 mid = (_startGlobalPos + _endGlobalPos) * 0.5f;
        Vector2 delta = _endGlobalPos - _startGlobalPos;
        float dist = delta.Length();
        Vector2 perp = dist > 1f
            ? new Vector2(-delta.Y / dist, delta.X / dist)
            : new Vector2(0f, -1f);
        if (perp.Y > 0f)
        {
            perp = -perp;
        }
        _controlGlobalPos = mid + perp * _arcOffset + new Vector2(0f, -55f);
    }

    private static Vector2 EvaluateQuadraticBezier(Vector2 p0, Vector2 p1, Vector2 p2, float t)
    {
        float u = 1f - t;
        return u * u * p0 + 2f * u * t * p1 + t * t * p2;
    }
}

internal static class AstesiaStarShapeHelper
{
    public static void DrawFourPointStar(
        CanvasItem canvas,
        Vector2[] poly8,
        Vector2 center,
        float outerRadius,
        float innerRadius,
        float rotationRad,
        Color color)
    {
        if (outerRadius < 0.5f || innerRadius < 0.25f)
        {
            return;
        }
        FillFourPointStar(poly8, center, outerRadius, innerRadius, rotationRad);
        canvas.DrawColoredPolygon(poly8, color);
    }

    public static void DrawElongatedStar(
        CanvasItem canvas,
        Vector2[] poly8,
        Vector2 center,
        float forwardRadius,
        float sideRadius,
        float innerRadius,
        float rotationRad,
        Color color)
    {
        if (forwardRadius < 0.5f || sideRadius < 0.5f || innerRadius < 0.25f)
        {
            return;
        }
        FillElongatedStar(poly8, center, forwardRadius, sideRadius, innerRadius, rotationRad);
        canvas.DrawColoredPolygon(poly8, color);
    }

    public static void FillFourPointStar(
        Vector2[] poly8,
        Vector2 center,
        float outerRadius,
        float innerRadius,
        float rotationRad)
    {
        for (int i = 0; i < 8; i++)
        {
            float a = rotationRad + i * (MathF.PI * 0.25f);
            float r = (i & 1) == 0 ? outerRadius : innerRadius;
            poly8[i] = center + new Vector2(MathF.Cos(a) * r, MathF.Sin(a) * r);
        }
    }

    public static void FillElongatedStar(
        Vector2[] poly8,
        Vector2 center,
        float forwardRadius,
        float sideRadius,
        float innerRadius,
        float rotationRad)
    {
        for (int i = 0; i < 8; i++)
        {
            float a = rotationRad + i * (MathF.PI * 0.25f);
            float r = (i & 1) != 0
                ? innerRadius
                : (i % 4 == 0 ? forwardRadius : sideRadius);
            poly8[i] = center + new Vector2(MathF.Cos(a) * r, MathF.Sin(a) * r);
        }
    }
}
