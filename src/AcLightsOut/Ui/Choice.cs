namespace AcLightsOut.Ui
{
    /// <summary>One option in a <see cref="SelectBox"/>: the stored value, the text shown and an optional payload.</summary>
    internal sealed class Choice
    {
        public Choice(string value, string text, object payload = null)
        {
            Value = value;
            Text = text;
            Payload = payload;
        }

        public string Value { get; private set; }
        public string Text { get; private set; }
        public object Payload { get; private set; }

        public override string ToString()
        {
            return Text;
        }
    }
}
