namespace VrBaseline.Authoring
{
    // A panel with values that can be changed by holding one and moving the hand. Places are those on the page.
    public interface IValueTurner
    {
        // Whether tenths of a step make sense for this value.
        bool StartTurn(int place);

        // False when nothing changed, such as at the end of a list. The count is 0 once the hand rests.
        bool Turn(int place, int count, bool tenths);

        void EndTurn();
    }
}
