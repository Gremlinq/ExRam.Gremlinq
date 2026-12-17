using System.Collections.Immutable;
using ExRam.Gremlinq.Core.Models;
using ExRam.Gremlinq.Core.Projections;
using ExRam.Gremlinq.Core.Steps;
using ExRam.Gremlinq.Core.Transformation;
using ExRam.Gremlinq.Tests.Entities;
using FluentAssertions;
using Gremlin.Net.Process.Traversal;
using static ExRam.Gremlinq.Core.GremlinQuerySource;

namespace ExRam.Gremlinq.Core.Tests
{
    public class TraversalSerializationTests
    {
        private sealed class MarkerStep : Step
        {
            public MarkerStep(string name)
            {
                Name = name;
            }

            public string Name { get; }
        }

        [Fact]
        public void A_step_that_serializes_to_several_instructions_adds_each_of_them() => OperatorsOf(
                [ConverterFactory.Create<MarkerStep, Instruction[]>(static (_, _, _, _) => [new Instruction("first"), new Instruction("second")])],
                new MarkerStep("several"))
            .Should()
            .Equal("first", "second");

        [Fact]
        public void A_step_that_serializes_to_another_step_adds_the_instruction_of_that_step() => OperatorsOf(
                [ConverterFactory.Create<MarkerStep, Step>(static (_, _, _, _) => FoldStep.Instance)],
                new MarkerStep("fold"))
            .Should()
            .Equal("fold");

        [Fact]
        public void A_step_that_no_converter_serializes_is_left_out() => OperatorsOf(
                [],
                new MarkerStep("unknown"),
                FoldStep.Instance)
            .Should()
            .Equal("fold");

        [Fact]
        public void A_step_that_serializes_to_neither_instructions_nor_steps_is_left_out() => OperatorsOf(
                [ConverterFactory.Create<MarkerStep, string>(static (step, _, _, _) => step.Name)],
                new MarkerStep("text"),
                FoldStep.Instance)
            .Should()
            .Equal("fold");

        [Fact]
        public void An_instruction_that_expands_to_several_instructions_adds_each_of_them() => OperatorsOf(
                [
                    ConverterFactory.Create<MarkerStep, Instruction>(static (step, _, _, _) => new Instruction(step.Name)),
                    ConverterFactory.Create<Instruction, Instruction[]>(static (instruction, _, _, _) => instruction.OperatorName == "expand"
                        ? [new Instruction("first"), new Instruction("second")]
                        : null)
                ],
                new MarkerStep("expand"))
            .Should()
            .Equal("first", "second");

        [Fact]
        public void An_instruction_that_expands_to_neither_instructions_nor_an_instruction_is_kept() => OperatorsOf(
                [
                    ConverterFactory.Create<MarkerStep, Instruction>(static (step, _, _, _) => new Instruction(step.Name)),
                    ConverterFactory.Create<Instruction, string>(static (instruction, _, _, _) => instruction.OperatorName == "keep"
                        ? "text"
                        : null)
                ],
                new MarkerStep("keep"))
            .Should()
            .Equal("keep");

        [Fact]
        public void As_followed_by_a_select_of_another_step_label_keeps_the_select() => OperatorsOf(
                [],
                new AsStep(new StepLabel<object>()),
                new SelectStepLabelStep(new StepLabel<object>()))
            .Should()
            .Equal("as", "select");

        [Fact]
        public void As_followed_by_a_select_of_several_step_labels_keeps_the_select()
        {
            var stepLabel = new StepLabel<object>();

            OperatorsOf(
                    [],
                    new AsStep(stepLabel),
                    new SelectStepLabelStep(ImmutableArray.Create<StepLabel>(stepLabel, new StepLabel<object>())))
                .Should()
                .Equal("as", "select");
        }

        [Fact]
        public void As_followed_by_as_of_the_same_step_label_adds_it_once()
        {
            var stepLabel = new StepLabel<object>();

            OperatorsOf(
                    [],
                    new AsStep(stepLabel),
                    new AsStep(stepLabel))
                .Should()
                .Equal("as");
        }

        [Fact]
        public void As_followed_by_as_of_another_step_label_keeps_both() => OperatorsOf(
                [],
                new AsStep(new StepLabel<object>()),
                new AsStep(new StepLabel<object>()))
            .Should()
            .Equal("as", "as");

        [Fact]
        public void HasLabel_after_two_hasLabel_steps_without_a_common_label_stays_discarded() => OperatorsOf(
                [],
                new HasLabelStep(["a"]),
                new HasLabelStep(["b"]),
                new HasLabelStep(["a"]))
            .Should()
            .Equal("none");

        [Fact]
        public void A_single_inject_before_E_is_left_out() => OperatorsOf(
                [],
                new InjectStep([1]),
                EStep.NoIds)
            .Should()
            .Equal("E");

        [Fact]
        public void A_single_inject_alone_is_kept() => OperatorsOf(
                [],
                new InjectStep([1]))
            .Should()
            .Equal("inject");

        [Fact]
        public void A_single_inject_before_another_step_than_V_or_E_is_kept() => OperatorsOf(
                [],
                new InjectStep([1]),
                FoldStep.Instance)
            .Should()
            .Equal("inject", "fold");

        [Fact]
        public void An_inject_of_several_elements_before_V_is_kept() => OperatorsOf(
                [],
                new InjectStep([1, 2]),
                VStep.NoIds)
            .Should()
            .Equal("inject", "V");

        [Fact]
        public void A_single_inject_before_V_after_another_step_is_kept() => OperatorsOf(
                [],
                FoldStep.Instance,
                new InjectStep([1]),
                VStep.NoIds)
            .Should()
            .Equal("fold", "inject", "V");

        private static IEnumerable<string> OperatorsOf(IConverterFactory[] converterFactories, params Step[] steps)
        {
            var query = g
                .ConfigureEnvironment(env => env
                    .UseModel(GraphModel.FromBaseTypes<Vertex, Edge>())
                    .ConfigureSerializer(serializer => converterFactories
                        .Aggregate(serializer, static (serializer, converterFactory) => serializer.Add(converterFactory))))
                .V()
                .AsAdmin()
                .ConfigureSteps<IGremlinQueryBase>(_ => Traversal.Empty.Push(steps), static _ => Projection.Empty);

            var environment = query
                .AsAdmin()
                .Environment;

            return environment.Serializer
                .TransformTo<Bytecode>()
                .From(query, environment)
                .StepInstructions
                .Select(static instruction => instruction.OperatorName);
        }
    }
}
