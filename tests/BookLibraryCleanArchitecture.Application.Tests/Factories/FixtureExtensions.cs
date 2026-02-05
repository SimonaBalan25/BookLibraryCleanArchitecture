using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using AutoFixture;

namespace BookLibraryCleanArchitecture.Application.Tests.Factories
{
    public static class FixtureExtensions
    {
        public static Fixture RegisterFixture([NotNull] this Fixture fixture,
                                              string stringParam = "name",
                                              string phoneNumber = "+1234",
                                              int intParam = 1,
                                              long longParam = 1,
                                              decimal decimalParam = 1,
                                              bool boolParam = true,
                                              DateTime? dateParam = null,
                                              Guid guidParam = default)
        {
            fixture.RepeatCount = 1;
            fixture.Register(() => stringParam);
            fixture.Register(() => intParam);
            fixture.Register<int?>(() => intParam);
            fixture.Register(() => boolParam);
            fixture.Register(() => longParam);
            fixture.Register(() => decimalParam);
            fixture.Register(() => dateParam ?? DateTime.MinValue);
            fixture.Register(() => guidParam);
            
            return fixture;
        }

        public static Fixture RemoveCircularPathError([NotNull] this Fixture fixture)
        {
            fixture.Behaviors.OfType<ThrowingRecursionBehavior>().ToList()
                   .ForEach(b => fixture.Behaviors.Remove(b));
            fixture.Behaviors.Add(new OmitOnRecursionBehavior());
            return fixture;
        }
    }
}
