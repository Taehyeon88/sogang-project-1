using NUnit.Framework;

//F11 WeightedPicker 검증. 가중치 비율대로 선택, 0 이하 제외, 모두 0이면 -1, 경계 난수 처리를 확인한다.
public class WeightedPickerTests
{
    [Test]
    public void 난수에_따라_가중치_비율대로_고른다()
    {
        float[] weights = { 1f, 3f };

        Assert.AreEqual(0, WeightedPicker.Pick(weights, () => 0f));
        Assert.AreEqual(0, WeightedPicker.Pick(weights, () => 0.24f));
        Assert.AreEqual(1, WeightedPicker.Pick(weights, () => 0.25f));
        Assert.AreEqual(1, WeightedPicker.Pick(weights, () => 0.99f));
    }

    [Test]
    public void 가중치가_0_이하인_항목은_제외된다()
    {
        float[] weights = { 0f, -5f, 2f, 0f };

        Assert.AreEqual(2, WeightedPicker.Pick(weights, () => 0f));
        Assert.AreEqual(2, WeightedPicker.Pick(weights, () => 0.99f));
    }

    [Test]
    public void 양수_가중치가_없으면_음수_1이다()
    {
        Assert.AreEqual(-1, WeightedPicker.Pick(new float[] { 0f, 0f }, () => 0.5f));
        Assert.AreEqual(-1, WeightedPicker.Pick(new float[0], () => 0.5f));
    }

    [Test]
    public void 난수가_1에_가까워도_범위를_벗어나지_않고_마지막_양수_항목을_고른다()
    {
        float[] weights = { 1f, 1f, 0f };

        Assert.AreEqual(1, WeightedPicker.Pick(weights, () => 1f));
    }

    [Test]
    public void 난수는_한_번만_소비한다()
    {
        int calls = 0;

        WeightedPicker.Pick(new float[] { 1f, 1f }, () =>
        {
            calls++;
            return 0.5f;
        });

        Assert.AreEqual(1, calls);
    }
}
