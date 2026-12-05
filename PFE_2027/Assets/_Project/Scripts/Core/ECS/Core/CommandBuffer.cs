using System.Collections.Generic;
using System.Threading;

namespace PFE.Core.ECS
{
    // Records deferred structural changes and executes them later, in the order they were recorded.
    // Changing the stores while a query iterates them is unsafe: the SparseSet swap-remove moves the last
    // element into the hole, so the query skips an entity and a held ref can point to another entity's data.
    public sealed class CommandBuffer
    {
        // Which stream holds the command and at which index: the order of the entries is the execution order
        private readonly struct Entry
        {
            public readonly ICommandStream stream;
            public readonly int index;

            public Entry(ICommandStream stream, int index)
            {
                this.stream = stream;
                this.index = index;
            }
        }

        private static int nextStreamID;

        private readonly List<Entry> entries = new();
        private readonly List<ICommandStream> streams = new(); // indexed by StreamID<TCommand>.Value, null until first use

        public int Count => entries.Count;

        public void Record<TCommand>(in TCommand command) where TCommand : struct, ICommand
        {
            var stream = GetOrCreateStream<TCommand>();
            entries.Add(new Entry(stream, stream.Push(command)));
        }

        // Shortcuts for the built-in commands
        public void AddComponent<T>(Entity entity, in T component) where T : struct, IEntityComponent
            => Record(new AddComponentCommand<T>(entity, component));

        public void RemoveComponent<T>(Entity entity) where T : struct, IEntityComponent
            => Record(new RemoveComponentCommand<T>(entity));

        public void DestroyEntity(Entity entity)
            => Record(new DestroyEntityCommand(entity));

        // A command recorded during the playback is executed in this same playback
        public void Playback(World world)
        {
            if (entries.Count == 0)
                return;

            try
            {
                for (int i = 0; i < entries.Count; i++)
                    entries[i].stream.Execute(world, entries[i].index);
            }
            finally
            {
                // Cleared even if a command throws, otherwise the same commands would replay every frame
                Clear();
            }
        }

        public void Clear()
        {
            entries.Clear();
            foreach (var stream in streams)
                stream?.Clear();
        }

        private CommandStream<TCommand> GetOrCreateStream<TCommand>() where TCommand : struct, ICommand
        {
            var streamID = StreamID<TCommand>.Value;
            while (streams.Count <= streamID)
                streams.Add(null);

            if (streams[streamID] is CommandStream<TCommand> stream)
                return stream;

            stream = new CommandStream<TCommand>();
            streams[streamID] = stream;
            return stream;
        }

        // One ID per command type, shared by every buffer (same idea as ComponentID<T>)
        private static class StreamID<TCommand> where TCommand : struct, ICommand
        {
            public static readonly int Value = Interlocked.Increment(ref nextStreamID) - 1;
        }

        private interface ICommandStream
        {
            void Execute(World world, int index);
            void Clear();
        }

        // Every recorded command of one type, stored unboxed
        private sealed class CommandStream<TCommand> : ICommandStream where TCommand : struct, ICommand
        {
            private readonly List<TCommand> commands = new();

            public int Push(in TCommand command)
            {
                commands.Add(command);
                return commands.Count - 1;
            }

            public void Execute(World world, int index) => commands[index].Execute(world);

            public void Clear() => commands.Clear();
        }
    }
}
