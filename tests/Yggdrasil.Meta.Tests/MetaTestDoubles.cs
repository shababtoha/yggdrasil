#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using System;
using System.Collections.Generic;
using Yggdrasil.Meta;

namespace Yggdrasil.Meta.Tests
{
    sealed class FixedRng : IRandomSource
    {
        readonly int value;

        public FixedRng(int value)
        {
            this.value = value;
        }

        public ulong State { get { return (ulong)value; } }

        public int NextInt(int exclusiveUpperBound)
        {
            return value % exclusiveUpperBound;
        }
    }

    sealed class ZeroRng : IRandomSource
    {
        public ulong State { get { return 0; } }

        public int NextInt(int exclusiveUpperBound)
        {
            return 0;
        }
    }

    /// <summary>Returns the queued values, then zero. Values are reduced modulo the requested bound.</summary>
    sealed class QueueRng : IRandomSource
    {
        readonly Queue<int> values;

        public QueueRng(params int[] values)
        {
            this.values = new Queue<int>(values);
        }

        public ulong State { get { return 0; } }

        public int NextInt(int exclusiveUpperBound)
        {
            int value = values.Count > 0 ? values.Dequeue() : 0;
            if (value < 0) value = 0;
            return value % exclusiveUpperBound;
        }
    }

    static class MetaHarness
    {
        public static readonly DateTime Start = new DateTime(2026, 11, 19, 16, 0, 0, DateTimeKind.Utc);

        public static MockMetaService New(Action<MockMetaOptions> configure)
        {
            var options = new MockMetaOptions
            {
                Store = new MemoryMetaStateStore(),
                Clock = () => Start,
                Random = new ZeroRng(),
            };
            if (configure != null) configure(options);
            return new MockMetaService(options);
        }

        public static MockMetaService NewPlayer()
        {
            return New(options =>
            {
                options.Random = null;
                options.Seed = MetaEconomy.DefaultSeed;
            });
        }
    }
}
