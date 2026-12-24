using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace VrBaseline.Player
{
    // Finds out where the player's real seat and table are: by sitting in the one and touching the other with a
    // controller. Asks whether both are still right when the player sits down for the first time.
    public class FurnitureMeasuring : MonoBehaviour
    {
        enum Step
        {
            None,
            Seat,
            FirstCorner,
            SecondCorner,
            BackEdge,
        }

        const string SeatRequest = "Sit down in your real seat, sit up straight\nand look ahead. Then pull a trigger.";
        const string StandingWarning = "It looks like you are standing. Sit down,\nlook ahead and pull a trigger.";
        const string FirstRequest = "Put the bottom end of a controller on a front corner\nof your real table and pull its trigger.";
        const string SecondRequest = "Now the other front corner.";
        const string BackRequest = "Now the back edge, anywhere.";
        const string TableWarning = "That is no table. Once more: bottom end of a controller\non a front corner, then pull its trigger.";
        const string OtherTableWarning = "Those corners are not as far apart as before.\nOnce more: a front corner first.";
        const string MatchQuestion = "The lines are your real seat and table.\nDo they match?";

        // Settled in the seat, before being asked anything.
        const float SitTime = 1f;

        // The bottom end of the controller's handle, seen from its pointing pose.
        static readonly Vector3 HandToEnd = new Vector3(0f, -0.065f, -0.13f);

        [SerializeField] PlayerRig _rig;
        [SerializeField] PlayerBody _body;
        [SerializeField] RealFurniture _furniture;
        [SerializeField] PromptPanel _prompt;
        [SerializeField] PanelPointer _pointer;
        [SerializeField] Transform _head;
        [SerializeField] NearFarInteractor[] _interactors;
        [Tooltip("The controllers of these interactors.")]
        [SerializeField] Transform[] _hands;
        [Tooltip("Show which end of each controller touches.")]
        [SerializeField] Transform[] _ends;
        [Tooltip("Stay where the front corners were touched.")]
        [SerializeField] Transform[] _marks;

        Step _step;
        // The same corners again, because everything has moved.
        bool _findsAgain;
        // Somebody with a very high seat pulls the trigger once more.
        bool _warned;
        Vector3 _first;
        Vector3 _second;
        float _satFor;
        bool _asksAboutLines;

        // The player is comparing them with what they feel.
        public bool ShowsLines => _asksAboutLines && _prompt.IsOpen;

        void OnDisable() => Go(Step.None);

        void Update()
        {
            if (_step != Step.None)
                Measure();
            else if (_furniture.IsDoubtful)
                WaitUntilSeated();
        }

        public void MeasureSeat()
        {
            _warned = false;
            Ask(Step.Seat, SeatRequest);
        }

        public void MeasureTable()
        {
            _findsAgain = false;
            Ask(Step.FirstCorner, FirstRequest);
        }

        public void Check()
        {
            Go(Step.None);
            AskAboutLines(MatchQuestion, ("They match", Trust), ("Put them right", FindAgain), ("Not now", Trust));
        }

        public void Forget()
        {
            _furniture.Room.seat = null;
            _furniture.Room.table = null;
            _furniture.Apply();
        }

        void Trust() => _furniture.IsDoubtful = false;

        // Two touches put both right. Without a table the seat has to be measured again.
        void FindAgain()
        {
            _findsAgain = _furniture.Room.table != null;
            if (_findsAgain)
                Ask(Step.FirstCorner, FirstRequest);
            else
                MeasureSeat();
        }

        // Only whoever really sits is asked: the seat may also be a place for somebody standing.
        void WaitUntilSeated()
        {
            bool sits = _furniture.HasSeat && _rig.IsSeated && !_rig.IsVehicle && !_rig.IsEditing && !_prompt.IsOpen
                && _furniture.Room.seat.IsAtHeight(_furniture.ToRoom(_head.position));
            _satFor = sits ? _satFor + Time.unscaledDeltaTime : 0f;
            if (_satFor > SitTime)
                Check();
        }

        void Measure()
        {
            if (!_prompt.IsOpen)
            {
                Go(Step.None);
                return;
            }
            _prompt.ComeAlong();
            for (int i = 0; i < _interactors.Length; i++)
            {
                if (_interactors[i].activateInput.ReadWasPerformedThisFrame() && !(_hands[i] == _pointer.PointingHand && _pointer.PointsAtButton))
                {
                    Take(_furniture.ToRoom(_ends[i].position));
                    return;
                }
            }
        }

        void Take(Vector3 touched)
        {
            _pointer.Buzz(0.6f);
            switch (_step)
            {
                case Step.Seat:
                    TakeSeat();
                    break;
                case Step.FirstCorner:
                    _first = touched;
                    Mark(0, touched);
                    Continue(Step.SecondCorner, SecondRequest);
                    break;
                case Step.SecondCorner:
                    _second = touched;
                    Mark(1, touched);
                    if (_findsAgain)
                        TakeMove();
                    else
                        Continue(Step.BackEdge, BackRequest);
                    break;
                case Step.BackEdge:
                    TakeTable(touched);
                    break;
            }
        }

        void TakeSeat()
        {
            Vector3 head = _furniture.ToRoom(_head.position);
            // The guessed size of somebody who has been sitting since the game started is too small.
            float standingEyes = _body.Measures.automatic ? Mathf.Max(BodyEstimate.UsualEyes, _body.Measures.Eyes) : _body.Measures.Eyes;
            if (!_warned && RealSeat.IsStanding(head, standingEyes))
            {
                _warned = true;
                _prompt.SetMessage(StandingWarning);
                return;
            }
            _furniture.Room.SetSeat(RealSeat.Of(head, _furniture.ToRoom(_head.rotation), standingEyes));
            Finish();
            if (_furniture.Room.table == null)
                AskAboutLines("Your seat is measured. Is there a table\nin front of it?", ("Measure it", MeasureTable), ("No table", null));
            else
                AskAboutLines(MatchQuestion, ("They match", null), ("Measure again", MeasureSeat));
        }

        void TakeTable(Vector3 back)
        {
            if (!RealTable.TryRead(_first, _second, back, out RealTable table))
            {
                Ask(Step.FirstCorner, TableWarning);
                return;
            }
            _furniture.Room.SetTable(table);
            Finish();
            AskAboutLines($"Your table: {Centimetres(table.width)} x {Centimetres(table.depth)} cm, {Centimetres(table.front.y)} cm high.\nDo the lines match it?",
                ("They match", null), ("Measure again", MeasureTable));
        }

        void TakeMove()
        {
            RealTable table = _furniture.Room.table;
            Vector3 before = table.front;
            if (!table.TryFind(_first, _second, _furniture.ToRoom(_head.rotation), out Pose move))
            {
                Ask(Step.FirstCorner, OtherTableWarning);
                return;
            }
            _furniture.Room.Move(move);
            Finish();
            AskAboutLines($"Put right by {Centimetres(Vector3.Distance(before, table.front))} cm and {Quaternion.Angle(Quaternion.identity, move.rotation):0} degrees.\nDo the lines match now?",
                ("They match", null), ("Once more", FindAgain));
        }

        public static int Centimetres(float metres) => Mathf.RoundToInt(metres * 100f);

        void Finish()
        {
            Go(Step.None);
            _furniture.Apply();
        }

        void Ask(Step step, string request)
        {
            Go(step);
            _asksAboutLines = false;
            _prompt.Ask(request, ("Cancel", null));
        }

        void AskAboutLines(string question, params (string Label, System.Action Action)[] answers)
        {
            _asksAboutLines = true;
            _prompt.Ask(question, answers);
        }

        void Continue(Step step, string request)
        {
            _step = step;
            _prompt.SetMessage(request);
        }

        // From the beginning of a measurement, or out of it.
        void Go(Step step)
        {
            _step = step;
            _satFor = 0f;
            bool touches = step == Step.FirstCorner;
            for (int i = 0; i < _ends.Length; i++)
            {
                if (_ends[i] == null)
                    continue;
                _ends[i].localPosition = HandToEnd;
                _ends[i].gameObject.SetActive(touches);
            }
            for (int i = 0; i < _marks.Length; i++)
            {
                if (_marks[i] != null)
                    _marks[i].gameObject.SetActive(false);
            }
        }

        void Mark(int index, Vector3 place)
        {
            _marks[index].localPosition = place;
            _marks[index].gameObject.SetActive(true);
        }
    }
}
