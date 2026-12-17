using System.Collections;
using System.Collections.Immutable;
using ExRam.Gremlinq.Core.Projections;
using ExRam.Gremlinq.Core.Steps;
using ExRam.Gremlinq.Core.Transformation;
using Gremlin.Net.Process.Traversal;
using static ExRam.Gremlinq.Core.Transformation.ConverterFactory;
using static ExRam.Gremlinq.Core.Serialization.Instructions;
using Gremlin.Net.Driver.Messages;
using Gremlin.Net.Driver;
using System.Runtime.CompilerServices;

namespace ExRam.Gremlinq.Core.Serialization
{
    /// <summary>
    /// Provides the default <see cref="ITransformer"/> instance for serializing queries to Gremlin bytecode.
    /// </summary>
    public static class Serializer
    {
        private sealed class ByteArrayToStringFallbackConverterFactory : IConverterFactory
        {
            private sealed class ByteArrayToStringFallbackConverter<TTarget> : IConverter<byte[], TTarget>
            {
                private readonly IGremlinQueryEnvironment _environment;

                public ByteArrayToStringFallbackConverter(IGremlinQueryEnvironment environment)
                {
                    _environment = environment;
                }

                bool IConverter<byte[], TTarget>.TryConvert(byte[] bytes, ITransformer defer, ITransformer recurse, out TTarget? value)
                {
                    ArgumentNullException.ThrowIfNull(bytes);
                    ArgumentNullException.ThrowIfNull(defer);
                    ArgumentNullException.ThrowIfNull(recurse);

                    if (recurse.TryTransform(Convert.ToBase64String(bytes), _environment, out string? requestedString) && requestedString is TTarget targetString)
                    {
                        value = targetString;
                        return true;
                    }

                    value = default;
                    return false;
                }
            }

            IConverter<TSource, TTarget>? IConverterFactory.TryCreate<TSource, TTarget>(IGremlinQueryEnvironment environment)
            {
                ArgumentNullException.ThrowIfNull(environment);

                if (!environment.SupportsTypeNatively(typeof(byte[])))
                {
                    if (typeof(TSource) == typeof(byte[]) && typeof(TTarget).IsAssignableFrom(typeof(string)))
                        return Unsafe.As<IConverter<TSource, TTarget>>(new ByteArrayToStringFallbackConverter<TTarget>(environment));
                }

                return null;
            }
        }

        private sealed class TimeSpanToDoubleConverterFactory : IConverterFactory
        {
            private sealed class TimeSpanToDoubleConverter<TTarget> : IConverter<TimeSpan, TTarget>
            {
                private readonly IGremlinQueryEnvironment _environment;

                public TimeSpanToDoubleConverter(IGremlinQueryEnvironment environment)
                {
                    _environment = environment;
                }

                bool IConverter<TimeSpan, TTarget>.TryConvert(TimeSpan timeSpan, ITransformer defer, ITransformer recurse, out TTarget? value)
                {
                    ArgumentNullException.ThrowIfNull(defer);
                    ArgumentNullException.ThrowIfNull(recurse);

                    if (recurse.TryTransform(timeSpan.TotalMilliseconds, _environment, out double? requestedDouble) && requestedDouble is TTarget targetDouble)
                    {
                        value = targetDouble;
                        return true;
                    }

                    value = default;
                    return false;
                }
            }

            IConverter<TSource, TTarget>? IConverterFactory.TryCreate<TSource, TTarget>(IGremlinQueryEnvironment environment)
            {
                ArgumentNullException.ThrowIfNull(environment);

                if (!environment.SupportsTypeNatively(typeof(TimeSpan)))
                {
                    if (typeof(TSource) == typeof(TimeSpan) && typeof(TTarget).IsAssignableFrom(typeof(double)))
                        return Unsafe.As<IConverter<TSource, TTarget>>(new TimeSpanToDoubleConverter<TTarget>(environment));
                }

                return null;
            }
        }

        /// <summary>
        /// The default serializer transformer that converts query steps to Gremlin bytecode instructions.
        /// </summary>
        /// <remarks>
        /// The instructions of a projection are serialized once per environment. The instructions of a <see cref="Bytecode"/>
        /// serialized from a query may therefore be shared with other <see cref="Bytecode"/> instances of the same environment
        /// and must not be changed.
        /// </remarks>
        public static readonly ITransformer Default = Transformer.SerializerEmpty
            .AddBaseConverters()
            .AddDefaultStepConverters();

        private static ITransformer AddBaseConverters(this ITransformer serializer) => serializer
            .Add(Chain<IGremlinQueryBase, Bytecode, GroovyGremlinScript>())
            .Add(Chain<IGremlinQueryBase, Bytecode, RequestMessage>())
            .Add(ConverterFactory
                .Create<IGremlinQueryBase, Bytecode>((query, env, _, recurse) =>
                {
                    var traversal = query.ToTraversal();
                    var bytecode = recurse
                        .TransformTo<Bytecode>()
                        .From(traversal, env);

                    // No step after none(), discard() or fail() runs, so the outer projection is left out.
                    // Only the last step of the outermost traversal counts.
                    if (traversal.Projection != Projection.Empty && !traversal.IsUnproductive())
                    {
                        bytecode.StepInstructions.AddRange(env is ICachingGremlinQueryEnvironment cachingEnvironment && ReferenceEquals(recurse, env.Serializer)
                            ? cachingEnvironment.GetOrAddProjectionInstructions(traversal.Projection, static (projection, env) => GetProjectionInstructions(projection, env, env.Serializer))
                            : GetProjectionInstructions(traversal.Projection, env, recurse));
                    }

                    return bytecode;
                }))
            .Add(new StepLabelSupportConverterFactory())
            .Add(ConverterFactory
                .Create<Traversal, Instruction[]>((traversal, env, _, recurse) =>
                {
                    var instructions = new List<Instruction>();

                    AddSteps(traversal.Steps, null, instructions, false, env, recurse);

                    return instructions.ToArray();
                }))
            .Add(ConverterFactory
                .Create<Traversal, Bytecode>((traversal, env, _, recurse) =>
                {
                    var byteCode = new Bytecode();

                    AddTraversal(traversal, byteCode.SourceInstructions, byteCode.StepInstructions, env, recurse);

                    return byteCode;
                }))
            .Add(ConverterFactory
                .Create<Bytecode, GroovyGremlinScript>((query, env, _, _) => query.ToGroovyScript(env)))
            .Add(ConverterFactory
                .Create<GroovyGremlinScript, RequestMessage>((query, env, _, _) => RequestMessage
                    .Build(Tokens.OpsEval)
                    .AddArgument(Tokens.ArgsGremlin, query.Script)
                    .AddArgument(Tokens.ArgsBindings, query.Bindings)
                    .AddAlias(env)
                    .Create()))
            .Add(ConverterFactory
                .Create<Bytecode, RequestMessage>((bytecode, env, _, _) => RequestMessage
                    .Build(Tokens.OpsBytecode)
                    .Processor(Tokens.ProcessorTraversal)
                    .AddArgument(Tokens.ArgsGremlin, bytecode)
                    .AddAlias(env)
                    .Create()))
            .Add(ConverterFactory
                .Create<DateTime, DateTimeOffset>((dateTime, _, _, _) => new DateTimeOffset(dateTime.ToUniversalTime())))
            .Add(ConverterFactory
                .Create<Key, T>((key, _, _, _) => key.RawKey as T))
            .Add(ConverterFactory
                .Create<Key, string>((key, _, _, _) => key.RawKey as string))
            .Add(new ByteArrayToStringFallbackConverterFactory())
            .Add(new TimeSpanToDoubleConverterFactory())
            .Add(Create<P, P>((p, env, _, recurse) =>
            {
                if (p.Value is null)
                    throw new NotSupportedException("Cannot serialize a P-predicate with a null-value.");

                var value = p.Value is IEnumerable enumerable && !env.SupportsType(enumerable.GetType())
                    ? SerializeItems(enumerable, recurse, env)
                    : recurse.TransformTo<object>().From((object)p.Value, env);

                var other = p.Other is { } otherP
                    ? recurse.TransformTo<object>().From(otherP, env) as P
                    : null;

                return ReferenceEquals(value, p.Value) && ReferenceEquals(other, p.Other)
                    ? p
                    : new P(p.OperatorName, value, other);
            }))
            .Add(Create<TextP, TextP>((textP, _, _, _) => textP))
            .Add(Create<Type, Type>((type, _, _, _) => type));

        private static Instruction[] GetProjectionInstructions(Projection projection, IGremlinQueryEnvironment environment, ITransformer recurse) => recurse
            .TransformTo<Instruction[]>()
            .From(projection.ToTraversal(environment), environment);

        private static void AddTraversal(Traversal traversal, List<Instruction>? maybeSourceInstructions, List<Instruction> stepInstructions, IGremlinQueryEnvironment env, ITransformer recurse) => AddSteps(traversal.Steps, maybeSourceInstructions, stepInstructions, true, env, recurse);

        private static void AddInstruction(Instruction instruction, List<Instruction>? maybeSourceInstructions, List<Instruction> stepInstructions, bool isSourceInstruction, IGremlinQueryEnvironment env, ITransformer recurse)
        {
            static void AddInnerInstruction(Instruction instruction, List<Instruction>? maybeSourceInstructions, List<Instruction> stepInstructions, bool isSourceInstruction)
            {
                if (isSourceInstruction)
                {
                    if (stepInstructions.Count == 0 && maybeSourceInstructions is { } sourceInstructions)
                        sourceInstructions.Add(instruction);
                    else
                        throw new InvalidOperationException("Attempted to add a source instruction after a step instruction has already been added.");
                }
                else
                    stepInstructions.Add(instruction);
            }

            if (recurse.TryTransform(instruction, env, out object? expansion))
            {
                if (expansion is Instruction[] expandedInnerInstructions)
                {
                    foreach (var expandedInnerInstruction in expandedInnerInstructions)
                    {
                        AddInnerInstruction(expandedInnerInstruction, maybeSourceInstructions, stepInstructions, isSourceInstruction);
                    }
                }
                else if (expansion is Instruction expandedInstruction)
                    AddInnerInstruction(expandedInstruction, maybeSourceInstructions, stepInstructions, isSourceInstruction);
                else
                    AddInnerInstruction(instruction, maybeSourceInstructions, stepInstructions, isSourceInstruction);
            }
            else
                AddInnerInstruction(instruction, maybeSourceInstructions, stepInstructions, isSourceInstruction);
        }

        private static void AddStep(Step step, List<Instruction>? maybeSourceInstructions, List<Instruction> stepInstructions, bool isSourceStep, IGremlinQueryEnvironment env, ITransformer recurse)
        {
            if (recurse.TryTransform(step, env, out object? expansion)) 
            {
                if (expansion is Instruction instruction)
                    AddInstruction(instruction, maybeSourceInstructions, stepInstructions, isSourceStep, env, recurse);
                else if (expansion is Instruction[] instructions)
                {
                    foreach (var expandedInstruction in instructions)
                    {
                        AddInstruction(expandedInstruction, maybeSourceInstructions, stepInstructions, isSourceStep, env, recurse);
                    }
                }
                else if (expansion is Step expandedStep)
                {
                    if (!ReferenceEquals(step, expandedStep))
                        AddStep(expandedStep, maybeSourceInstructions, stepInstructions, isSourceStep, env, recurse);
                }
                else if (expansion is Step[] expandedSteps)
                {
                    foreach (var innerExpandedStep in expandedSteps)
                    {
                        AddStep(innerExpandedStep, maybeSourceInstructions, stepInstructions, isSourceStep, env, recurse);
                    }
                }
                else if (expansion is Traversal traversal)
                    AddTraversal(traversal, maybeSourceInstructions, stepInstructions, env, recurse);
            }
        }

        private static void AddSteps(ReadOnlySpan<Step> steps, List<Instruction>? maybeSourceInstructions, List<Instruction> stepInstructions, bool isSourceStep, IGremlinQueryEnvironment env, ITransformer recurse)
        {
            for (var i = 0; i < steps.Length; i++)
            {
                var j = i + 1;
                var step = steps[i];

                if (step is ISourceStep)
                {
                    if (!isSourceStep)
                        throw new InvalidOperationException("Attempted to add a source instruction after a step instruction has already been added.");
                }
                else if (isSourceStep)
                {
                    AddSteps(steps[i..], maybeSourceInstructions, stepInstructions, false, env, recurse);

                    return;
                }

                if (step is AsStep asStep)
                {
                    AddStep(asStep, maybeSourceInstructions, stepInstructions, isSourceStep, env, recurse);

                    for (; j < steps.Length; j++)
                    {
                        if (steps[j] is SelectStepLabelStep { StepLabels: [var selectedStepLabel] } && ReferenceEquals(asStep.StepLabel, selectedStepLabel))
                            continue;

                        if (steps[j] is AsStep { StepLabel: { } markedStepLabel } && markedStepLabel.Equals(asStep.StepLabel))
                            continue;

                        break;
                    }

                    i = j - 1;
                }
                else if (step is IdentityStep identityStep)
                {
                    AddStep(identityStep, maybeSourceInstructions, stepInstructions, isSourceStep, env, recurse);

                    for (; j < steps.Length; j++)
                    {
                        if (steps[j] is IdentityStep)
                            continue;

                        break;
                    }

                    i = j - 1;
                }
                else if (step.IsDiscard())
                {
                    AddStep(step, maybeSourceInstructions, stepInstructions, isSourceStep, env, recurse);

                    for (; j < steps.Length; j++)
                    {
                        if (steps[j].IsDiscard())
                            continue;

                        break;
                    }

                    i = j - 1;
                }
                else if (step is HasLabelStep hasLabelStep1)
                {
                    Step newStep = hasLabelStep1;

                    for (; j < steps.Length; j++)
                    {
                        if (steps[j] is HasLabelStep hasLabelStep2)
                        {
                            if (newStep is HasLabelStep newHasLabelStep)
                            {
                                var intersection = hasLabelStep2.Labels
                                    .Intersect(newHasLabelStep.Labels)
                                    .ToImmutableArray();

                                newStep = intersection.Length > 0
                                    ? new HasLabelStep(intersection)
                                    : env.GetDiscardStep();
                            }

                            continue;
                        }

                        break;
                    }

                    AddStep(newStep, maybeSourceInstructions, stepInstructions, isSourceStep, env, recurse);
                    i = j - 1;
                }
                else if (step is HasPredicateStep hasPredicateStep1)
                {
                    for (; j < steps.Length; j++)
                    {
                        if (steps[j] is HasPredicateStep hasPredicateStep2 && hasPredicateStep1.Key == hasPredicateStep2.Key)
                        {
                            hasPredicateStep1 = new HasPredicateStep(hasPredicateStep2.Key, hasPredicateStep1.Predicate.And(hasPredicateStep2.Predicate));
                            continue;
                        }

                        break;
                    }

                    AddStep(hasPredicateStep1, maybeSourceInstructions, stepInstructions, isSourceStep, env, recurse);
                    i = j - 1;
                }
                else if (!(step is InjectStep { Elements.Length: 1 } && i == 0 && steps.Length > 1 && (steps[1] is VStep || steps[1] is EStep)))
                    AddStep(step, maybeSourceInstructions, stepInstructions, isSourceStep, env, recurse);
            }
        }

        private static ITransformer AddDefaultStepConverters(this ITransformer serializer) => serializer
            .Add<AddEStep>((step, env, _, recurse) => CreateInstruction("addE", recurse, env, step.Label))
            .Add<AddEStep.ToLabelStep>((step, env, _, recurse) => CreateInstruction("to", recurse, env, step.StepLabel))
            .Add<AddEStep.ToTraversalStep>((step, env, _, recurse) => CreateInstruction("to", recurse, env, step.Traversal))
            .Add<AddEStep.FromLabelStep>((step, env, _, recurse) => CreateInstruction("from", recurse, env, step.StepLabel))
            .Add<AddEStep.FromTraversalStep>((step, env, _, recurse) => CreateInstruction("from", recurse, env, step.Traversal))
            .Add<AddVStep>((step, env, _, recurse) => CreateInstruction("addV", recurse, env, step.Label))
            .Add<AndStep>((step, env, _, recurse) => CreateInstruction("and", recurse, env, step.Traversals))
            .Add<AggregateStep>((step, env, _, recurse) => step.Scope.Equals(Scope.Global)
                ? CreateInstruction("aggregate", recurse, env, step.StepLabel)
                : CreateInstruction("aggregate", recurse, env, step.Scope, step.StepLabel))
            .Add<AsStep>((step, env, _, recurse) => CreateInstruction("as", recurse, env, step.StepLabel))
            .Add<AsStringStep>((_, _, _, _) => asString)
            .Add<AsDateStep>((_, _, _, _) => asDate)
            .Add<AsNumberStep>((step, env, _, recurse) => CreateInstruction("asNumber", recurse, env, step.GType))
            .Add<BarrierStep>((_, _, _, _) => barrier)
            .Add<BothStep>((step, env, _, recurse) => CreateInstruction("both", recurse, env, step.Labels))
            .Add<BothEStep>((step, env, _, recurse) => CreateInstruction("bothE", recurse, env, step.Labels))
            .Add<BothVStep>((_, _, _, _) => bothV)
            .Add<CapStep>((step, env, _, recurse) => CreateInstruction("cap", recurse, env, step.StepLabel))
            .Add<ChooseOptionTraversalStep>((step, env, _, recurse) => CreateInstruction("choose", recurse, env, step.Traversal))
            .Add<ChoosePredicateStep>((step, env, _, recurse) => step.ElseTraversal is { } elseTraversal
                ? CreateInstruction(
                    "choose",
                    recurse,
                    env,
                    step.Predicate,
                    step.ThenTraversal,
                    elseTraversal)
                : CreateInstruction(
                    "choose",
                    recurse,
                    env,
                    step.Predicate,
                    step.ThenTraversal))
            .Add<ChooseTraversalStep>((step, env, _, recurse) => step.ElseTraversal is { } elseTraversal
                ? CreateInstruction(
                    "choose",
                    recurse,
                    env,
                    step.IfTraversal,
                    step.ThenTraversal,
                    elseTraversal)
                : CreateInstruction(
                    "choose",
                    recurse,
                    env,
                    step.IfTraversal,
                    step.ThenTraversal))
            .Add<CoalesceStep>((step, env, _, recurse) => CreateInstruction("coalesce", recurse, env, step.Traversals))
            .Add<CoinStep>((step, env, _, recurse) => CreateInstruction("coin", recurse, env, step.Probability))
            .Add<ConcatStringsStep>((step, env, _, recurse) => CreateInstruction("concat", recurse, env, step.Strings))
            .Add<ConcatTraversalsStep>((step, env, _, recurse) => CreateInstruction("concat", recurse, env, step.Traversals))
            .Add<ConstantStep>((step, env, _, recurse) => CreateInstruction("constant", recurse, env, step.Value))
            .Add<CountStep>((step, env, _, recurse) => step.Scope.Equals(Scope.Local)
                ? CreateInstruction("count", recurse, env, step.Scope)
                : count)
            .Add<CyclicPathStep>((_, _, _, _) => cyclicPath)
            .Add<DateAddStep>((step, env, _, recurse) => CreateInstruction("dateAdd", recurse, env, step.DateToken, step.Value))
            .Add<DateDiffStep.Constant>((step, env, _, recurse) => CreateInstruction("dateDiff", recurse, env, step.Value))
            .Add<DateDiffStep.Traversal>((step, env, _, recurse) => CreateInstruction("dateDiff", recurse, env, step.ValueTraversal))
            .Add<DedupStep>((step, env, _, recurse) => step.Scope.Equals(Scope.Local)
                ? CreateInstruction("dedup", recurse, env, step.Scope)
                : dedup)
            .Add<DiscardStep>((_, _, _, _) => discard)
            .Add<DropStep>((_, _, _, _) => drop)
            .Add<ElementMapStep>((step, env, _, recurse) => elementMap)
            .Add<EmitStep>((_, _, _, _) => emit)
            .Add<EStep>((step, env, _, recurse) => CreateInstruction("E", recurse, env, step.Ids))
            .Add<ExplainStep>((_, _, _, _) => explain)
            .Add<FailStep>((step, env, _, recurse) => step.Message is { } message
                ? CreateInstruction("fail", recurse, env, message)
                : fail)
            .Add<FoldStep>((_, _, _, _) => fold)
            .Add<FormatStep>((step, env, _, recurse) =>
            {
                var stringArguments = new string?[step.Arguments.Length];

                for (var i = 0; i < step.Arguments.Length; i++)
                {
                    stringArguments[i] = step.Arguments[i] switch
                    {
                        string stringArgument => stringArgument,
                        StepLabel stepLabel => $$"""%{{{recurse.TransformTo<string>().From(stepLabel, env)}}}""",
                        var other => other?.ToString()
                    };
                }

                return CreateInstruction("format", recurse, env, string.Format(step.Format, stringArguments));
            })
            .Add<FormatStep.By>((step, env, _, recurse) => CreateInstruction("by", recurse, env, step.Traversal))
            .Add<FilterStep.ByTraversalStep>((step, env, _, recurse) => CreateInstruction("filter", recurse, env, step.Traversal))
            .Add<FlatMapStep>((step, env, _, recurse) => CreateInstruction("flatMap", recurse, env, step.Traversal))
            .Add<GroupStep>((_, _, _, _) => group)
            .Add<GroupStep.ByTraversalStep>((step, env, _, recurse) => CreateInstruction("by", recurse, env, step.Traversal))
            .Add<GroupStep.ByKeyStep>((step, env, _, recurse) => CreateInstruction("by", recurse, env, step.Key))
            .Add<HasStep>((step, env, _, recurse) => CreateInstruction("has", recurse, env, step.Key))
            .Add<HasKeyStep>((step, env, _, recurse) => CreateInstruction(
                "hasKey",
                recurse,
                env,
                step.Argument is P { OperatorName: "eq", Value:{ } pValue }
                    ? pValue
                    : step.Argument))
            .Add<HasPredicateStep>((step, env, _, recurse) => CreateInstruction(
                "has",
                recurse,
                env,
                step.Key,
                step.Predicate is { OperatorName: "eq", Value: { } predicateValue }
                    ? predicateValue
                    : step.Predicate))
            .Add<HasTraversalStep>((step, env, _, recurse) => CreateInstruction("has", recurse, env, step.Key, step.Traversal))
            .Add<HasLabelStep>((step, env, _, recurse) => CreateInstruction("hasLabel", recurse, env, step.Labels))
            .Add<HasNotStep>((step, env, _, recurse) => CreateInstruction("hasNot", recurse, env, step.Key))
            .Add<HasValueStep>((step, env, _, recurse) => CreateInstruction(
                "hasValue",
                recurse,
                env,
                step.Argument is P { OperatorName: "eq", Value: { } pValue }
                    ? pValue
                    : step.Argument))
            .Add<IdentityStep>((_, _, _, _) => identity)
            .Add<IdStep>((_, _, _, _) => id)
            .Add<InjectStep>((step, env, _, recurse) => CreateInstruction("inject", recurse, env, step.Elements))
            .Add<InEStep>((step, env, _, recurse) => CreateInstruction("inE", recurse, env, step.Labels))
            .Add<InStep>((step, env, _, recurse) => CreateInstruction("in", recurse, env, step.Labels))
            .Add<InVStep>((_, _, _, _) => inV)
            .Add<IsStep>((step, env, _, recurse) => CreateInstruction(
                "is",
                recurse,
                env,
                step.Predicate is { OperatorName: "eq", Value: { } predicateValue }
                    ? predicateValue
                    : step.Predicate))
            .Add<KeyStep>((_, _, _, _) => key)
            .Add<LabelStep>((_, _, _, _) => label)
            .Add<LengthStep>((step, env, _, recurse) => step.Scope.Equals(Scope.Local)
                ? CreateInstruction("length", recurse, env, step.Scope)
                : length)
            .Add<LimitStep>((step, env, _, recurse) => step.Scope.Equals(Scope.Local)
                ? CreateInstruction("limit", recurse, env, step.Scope, step.Count)
                : CreateInstruction("limit", recurse, env, step.Count))
            .Add<LocalStep>((step, env, _, recurse) => CreateInstruction("local", recurse, env, step.Traversal))
            .Add<MaxStep>((step, env, _, recurse) => step.Scope.Equals(Scope.Local)
                ? CreateInstruction("max", recurse, env, step.Scope)
                : max)
            .Add<MatchStep>((step, env, _, recurse) => CreateInstruction("match", recurse, env, step.Traversals))
            .Add<MapStep>((step, env, _, recurse) => CreateInstruction("map", recurse, env, step.Traversal))
            .Add<MeanStep>((step, env, _, recurse) => step.Scope.Equals(Scope.Local)
                ? CreateInstruction("mean", recurse, env, step.Scope)
                : mean)
            .Add<MinStep>((step, env, _, recurse) => step.Scope.Equals(Scope.Local)
                ? CreateInstruction("min", recurse, env, step.Scope)
                : min)
            .Add<NoneStep>((_, _, _, _) => none)
            .Add<NotStep>((step, env, _, recurse) => CreateInstruction("not", recurse, env, step.Traversal))
            .Add<OptionalStep>((step, env, _, recurse) => CreateInstruction("optional", recurse, env, step.Traversal))
            .Add<OptionTraversalStep>((step, env, _, recurse) => CreateInstruction("option", recurse, env, step.Guard ?? Pick.None, step.OptionTraversal))
            .Add<OrderStep>((step, env, _, recurse) => step.Scope.Equals(Scope.Local)
                ? CreateInstruction("order", recurse, env, step.Scope)
                : order)
            .Add<OrderStep.ByMemberStep>((step, env, _, recurse) => CreateInstruction("by", recurse, env, step.Key, step.Order))
            .Add<OrderStep.ByTraversalStep>((step, env, _, recurse) => CreateInstruction("by", recurse, env, step.Traversal, step.Order))
            .Add<OrStep>((step, env, _, recurse) => CreateInstruction("or", recurse, env, step.Traversals))
            .Add<OutStep>((step, env, _, recurse) => CreateInstruction("out", recurse, env, step.Labels))
            .Add<OutEStep>((step, env, _, recurse) => CreateInstruction("outE", recurse, env, step.Labels))
            .Add<OutVStep>((_, _, _, _) => outV)
            .Add<OtherVStep>((_, _, _, _) => otherV)
            .Add<PathStep>((_, _, _, _) => path)
            .Add<ProfileStep>((_, _, _, _) => profile)
            .Add<PropertiesStep>((step, env, _, recurse) => CreateInstruction("properties", recurse, env, step.Keys))
            .Add<PropertyStep.ByKeyStep>((step, env, _, recurse) =>
            {
                if (T.Id.Equals(step.Key.RawKey) && !Cardinality.Single.Equals(step.Cardinality ?? Cardinality.Single))
                    throw new NotSupportedException("Cannot have an id property on non-single cardinality.");

                var i = 0;
                object?[] arguments;

                if (step.Cardinality != null && !T.Id.Equals(step.Key.RawKey))
                {
                    arguments = new object?[step.MetaProperties.Length * 2 + 3];
                    arguments[i++] = recurse.NullAwareSerialize(step.Cardinality, env);
                }
                else
                    arguments = new object?[step.MetaProperties.Length * 2 + 2];

                arguments[i++] = recurse.NullAwareSerialize(step.Key, env);
                arguments[i++] = recurse.NullAwareSerialize(step.Value, env);

                for (var j = 0; j < step.MetaProperties.Length; j++)
                {
                    arguments[i++] = recurse.NullAwareSerialize(step.MetaProperties[j].Key, env);
                    arguments[i++] = recurse.NullAwareSerialize(step.MetaProperties[j].Value, env);
                }

                return new Instruction("property", arguments);
            })
            .Add<ProjectStep>((step, env, _, recurse) => CreateInstruction("project", recurse, env, step.Projections))
            .Add<ProjectStep.ByTraversalStep>((step, env, _, recurse) => CreateInstruction("by", recurse, env, step.Traversal))
            .Add<ProjectStep.ByKeyStep>((step, env, _, recurse) => CreateInstruction("by", recurse, env, step.Key))
            .Add<RangeStep>((step, env, _, recurse) => step.Scope.Equals(Scope.Local)
                ? CreateInstruction("range", recurse, env, step.Scope, step.Lower, step.Upper)
                : CreateInstruction("range", recurse, env, step.Lower, step.Upper))
            .Add<RepeatStep>((step, env, _, recurse) => CreateInstruction("repeat", recurse, env, step.Traversal))
            .Add<ReplaceStep>((step, env, _, recurse) => CreateInstruction("replace", recurse, env, step.OldValue, step.NewValue))
            .Add<ReverseStep>((_, _, _, _) => reverse)
            .Add<SelectColumnStep>((step, env, _, recurse) => CreateInstruction("select", recurse, env, step.Column))
            .Add<SelectKeysStep>((step, env, _, recurse) => CreateInstruction("select", recurse, env, step.Keys))
            .Add<SelectStepLabelStep>((step, env, _, recurse) => CreateInstruction("select", recurse, env, step.StepLabels))
            .Add<SideEffectStep>((step, env, _, recurse) => CreateInstruction("sideEffect", recurse, env, step.Traversal))
            .Add<SimplePathStep>((_, _, _, _) => simplePath)
            .Add<SkipStep>((step, env, _, recurse) => step.Scope.Equals(Scope.Local)
                ? CreateInstruction("skip", recurse, env, step.Scope, step.Count)
                : CreateInstruction("skip", recurse, env, step.Count))
            .Add<SubstringStep>((step, env, _, recurse) =>
            {
                var endIndex = step.Range.End.Value;
                var startIndex = step.Range.Start.Value;

                if (step.Range.End.IsFromEnd)
                {
                    if (endIndex == 0)
                    {
                        if (!step.Range.Start.IsFromEnd || startIndex >= 0)
                            return CreateInstruction("substring", recurse, env, step.Scope, (step.Range.Start.IsFromEnd ? -1 : 1) * startIndex);

                        startIndex = 0;
                    }
                    else
                    {
                        endIndex = -endIndex;

                        if (step.Range.Start.IsFromEnd)
                        {
                            startIndex = -startIndex;

                            if (endIndex - startIndex < 0)
                                startIndex = endIndex = 0;
                        }
                    }
                }
                else
                {
                    if (step.Range.Start.IsFromEnd)
                        startIndex = -startIndex;
                    else if (endIndex - startIndex < 0)
                        startIndex = endIndex = 0;
                }

                return CreateInstruction("substring", recurse, env, step.Scope, startIndex, endIndex);
            })
            .Add<SumStep>((step, env, _, recurse) => step.Scope.Equals(Scope.Local)
                ? CreateInstruction("sum", recurse, env, step.Scope)
                : sum)
            .Add<TailStep>((step, env, _, recurse) => step.Scope.Equals(Scope.Local)
                ? CreateInstruction("tail", recurse, env, step.Scope, step.Count)
                : CreateInstruction("tail", recurse, env, step.Count))
            .Add<TimesStep>((step, env, _, recurse) => CreateInstruction("times", recurse, env, step.Count))
            .Add<ToLowerStep>((step, env, _, recurse) => step.Scope.Equals(Scope.Local)
                ? CreateInstruction("toLower", recurse, env, step.Scope)
                : toLower)
            .Add<ToUpperStep>((step, env, _, recurse) => step.Scope.Equals(Scope.Local)
                ? CreateInstruction("toUpper", recurse, env, step.Scope)
                : toUpper)
            .Add<TreeStep>((_, _, _, _) => tree)
            .Add<TreeStep.ByIdentityStep>((_, _, _, _) => by)
            .Add<TreeStep.ByKeyStep>((step, env, _, recurse) => CreateInstruction("by", recurse, env, step.Key))
            .Add<TrimStep>((step, env, _, recurse) => step.Scope.Equals(Scope.Local)
                ? CreateInstruction(nameof(trim), recurse, env, step.Scope)
                : trim)
            .Add<TrimEndStep>((step, env, _, recurse) => step.Scope.Equals(Scope.Local)
                ? CreateInstruction(nameof(rTrim), recurse, env, step.Scope)
                : rTrim)
            .Add<TrimStartStep>((step, env, _, recurse) => step.Scope.Equals(Scope.Local)
                ? CreateInstruction(nameof(lTrim), recurse, env, step.Scope)
                : lTrim)
            .Add<UnfoldStep>((_, _, _, _) => unfold)
            .Add<UnionStep>((step, env, _, recurse) => CreateInstruction("union", recurse, env, step.Traversals))
            .Add<UntilStep>((step, env, _, recurse) => CreateInstruction("until", recurse, env, step.Traversal))
            .Add<ValueStep>((_, _, _, _) => value)
            .Add<ValueMapStep>((step, env, _, recurse) => CreateInstruction("valueMap", recurse, env, step.Keys))
            .Add<ValuesStep>((step, env, _, recurse) => CreateInstruction("values", recurse, env, step.Keys))
            .Add<VStep>((step, env, _, recurse) => CreateInstruction("V", recurse, env, step.Ids))
            .Add<WhereTraversalStep>((step, env, _, recurse) => CreateInstruction("where", recurse, env, step.Traversal))
            .Add<WithSideEffectStep>((step, env, _, recurse) => CreateInstruction("withSideEffect", recurse, env, step.Label, step.Value))
            .Add<WherePredicateStep>((step, env, _, recurse) => CreateInstruction("where", recurse, env, step.Predicate))
            .Add<WherePredicateStep.ByMemberStep>((step, env, _, recurse) => step.Key is { } key
                ? CreateInstruction("by", recurse, env, key)
                : by)
            .Add<WhereStepLabelAndPredicateStep>((step, env, _, recurse) => CreateInstruction("where", recurse, env, step.StepLabel, step.Predicate));

        private static ITransformer Add<TSource>(this ITransformer serializer, Func<TSource, IGremlinQueryEnvironment, ITransformer, ITransformer, Instruction?> converter) => serializer
            .Add(Create(converter));

        private static Instruction CreateInstruction<TParam>(string name, ITransformer recurse, IGremlinQueryEnvironment env, TParam parameter) => new(
            name,
            recurse.NullAwareSerialize(parameter, env));

        private static Instruction CreateInstruction<TParam1, TParam2>(string name, ITransformer recurse, IGremlinQueryEnvironment env, TParam1 parameter1, TParam2 parameter2) => new(
            name,
            recurse.NullAwareSerialize(parameter1, env),
            recurse.NullAwareSerialize(parameter2, env));

        private static Instruction CreateInstruction<TParam1, TParam2, TParam3>(string name, ITransformer recurse, IGremlinQueryEnvironment env, TParam1 parameter1, TParam2 parameter2, TParam3 parameter3) => new(
            name,
            recurse.NullAwareSerialize(parameter1, env),
            recurse.NullAwareSerialize(parameter2, env),
            recurse.NullAwareSerialize(parameter3, env));

        private static Instruction CreateInstruction(string name, ITransformer recurse, IGremlinQueryEnvironment env, object[] parameters) => CreateInstruction(name, recurse, env, parameters.AsSpan());

        private static Instruction CreateInstruction<TParam>(string name, ITransformer recurse, IGremlinQueryEnvironment env, ImmutableArray<TParam> parameters) => CreateInstruction(name, recurse, env, parameters.AsSpan());

        private static Instruction CreateInstruction<TParam>(string name, ITransformer recurse, IGremlinQueryEnvironment env, ReadOnlySpan<TParam> parameters)
        {
            if (parameters.Length == 0)
                return new Instruction(name);

            var arguments = new object?[parameters.Length];

            for (var i = 0; i < parameters.Length; i++)
            {
                arguments[i] = recurse.NullAwareSerialize(parameters[i], env);
            }

            return new Instruction(name, arguments);
        }

        private static object? NullAwareSerialize<TParam>(this ITransformer serializer, TParam maybeParameter, IGremlinQueryEnvironment env) => maybeParameter is { } parameter
            ? serializer.TransformTo<object>().From(parameter, env)
            : null;

        private static object[] SerializeItems(IEnumerable enumerable, ITransformer recurse, IGremlinQueryEnvironment env)
        {
            if (enumerable is IList list)
            {
                var items = new object[list.Count];

                for (var i = 0; i < items.Length; i++)
                {
                    items[i] = recurse.TransformTo<object>().From(list[i], env);
                }

                return items;
            }

            if (enumerable is ICollection collection)
            {
                var items = new object[collection.Count];
                var i = 0;

                foreach (var item in collection)
                {
                    items[i++] = recurse.TransformTo<object>().From(item, env);
                }

                return items;
            }

            var collectedItems = new List<object>();

            foreach (var item in enumerable)
            {
                collectedItems.Add(recurse.TransformTo<object>().From(item, env));
            }

            return collectedItems.ToArray();
        }
    }
}

