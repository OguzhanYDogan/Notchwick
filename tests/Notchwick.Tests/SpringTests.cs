using Notchwick.Core.Motion;

namespace Notchwick.Tests;

public class SpringTests
{
    private const double Frame = 1 / 60.0;

    [Fact]
    public void Comes_to_rest_exactly_on_the_target()
    {
        var spring = new Spring(420, 30) { Target = 100 };
        var frames = 0;
        while (spring.Step(Frame)) Assert.True(++frames < 120, "still moving after two seconds");
        Assert.Equal(100, spring.Value);
        Assert.False(spring.IsMoving);
    }

    [Fact]
    public void New_target_on_the_way_keeps_position_and_speed()
    {
        var spring = new Spring(420, 30) { Target = 100 };
        for (var i = 0; i < 5; i++) spring.Step(Frame);
        var (value, velocity) = (spring.Value, spring.Velocity);
        spring.Target = 0;
        Assert.Equal((value, velocity), (spring.Value, spring.Velocity));
        spring.Step(Frame / 10);
        Assert.True(spring.Velocity > 0); // still on its old way, slowing down
    }

    [Fact]
    public void A_long_pause_does_not_make_it_explode()
    {
        var spring = new Spring(420, 30) { Target = 100 };
        spring.Step(30);
        Assert.InRange(spring.Value, 0, 120);
    }

    [Fact]
    public void Snap_does_not_move()
    {
        var spring = new Spring(420, 30);
        spring.Snap(42);
        Assert.Equal(42, spring.Value);
        Assert.False(spring.Step(Frame));
    }
}
