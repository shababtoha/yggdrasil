#nullable enable
using System;

namespace Yggdrasil.Rules
{
    /// <summary>
    /// Portrait stand-in. Unity assets point at a sprite; the rules only need the reference to be present.
    /// </summary>
    public sealed class CardArtwork
    {
        public static readonly CardArtwork Present = new CardArtwork();
    }

    /// <summary>Normalized portrait crop. Same fields Unity serializes on <c>Rect</c>.</summary>
    public struct ArtworkRect
    {
        public float x;
        public float y;
        public float width;
        public float height;

        public ArtworkRect(float x, float y, float width, float height)
        {
            this.x = x;
            this.y = y;
            this.width = width;
            this.height = height;
        }
    }

    /// <summary>Headless stand-in for the Unity border-style asset. Combat rules do not read it.</summary>
    public sealed class CardBorderStyle
    {
    }

    /// <summary>Headless stand-in for the Unity motion-profile asset. Combat rules do not read it.</summary>
    public sealed class CardMotionProfile
    {
    }

    /// <summary>Gold, silver, and bronze frame colors. Replaces <c>UnityEngine.Color</c>.</summary>
    public readonly struct CardTint
    {
        public readonly float r;
        public readonly float g;
        public readonly float b;
        public readonly float a;

        public CardTint(float r, float g, float b, float a = 1f)
        {
            this.r = r;
            this.g = g;
            this.b = b;
            this.a = a;
        }
    }

    /// <summary>
    /// Practice-deck list loaded from Unity YAML. The client keeps its ScriptableObject
    /// of the same shape; this type is the headless data.
    /// </summary>
    public sealed class CardPracticeSession
    {
        public string title = "";
        public CardDefinition[] cards = Array.Empty<CardDefinition>();
        public CardDefinition[] opponentCards = Array.Empty<CardDefinition>();
        public string startingSelectedCardId = "";
        public int openingHandSize;
        public bool useRoundEnergy = true;
        public bool randomOpponent = true;
        public int practiceRoundLimit = 10;
        public int handLimit = 10;
    }
}
