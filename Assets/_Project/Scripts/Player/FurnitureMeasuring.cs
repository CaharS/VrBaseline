using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace VrBaseline.Player
{
    // Finds out where the player's real seat, table and other things are: by sitting in the one and touching the rest
    // with a controller. Asks whether everything is still right when the player sits down for the first time.
    public class FurnitureMeasuring : MonoBehaviour
    {
        enum Step
        {
            None,
            Seat,
            FirstTouch,
            SecondTouch,
            ThirdTouch,
        }

        const string SeatRequest = "Sit down in your real seat, sit up straight\nand look ahead. Then pull a trigger.";
        const string StandingWarning = "It looks like you are standing. Sit down,\nlook ahead and pull a trigger.";
        const string OtherPlaceWarning = "Those two are not as far apart as before.\nOnce more: the first one.";
        const string OnlyPoles = "Two touches cannot put poles right.\nMeasure them again, or a wall or a table as well.";
        const string MatchQuestion = "The lines are your real seat and table.\nDo they match?";
        const string MatchAllQuestion = "This is everything you measured.\nDoes it match what is really there?";

        // Settled in the seat, before being asked anything.
        const float SitTime = 1f;

        // The bottom end of the controller's handle, seen from its pointing pose.
        internal static readonly Vector3 HandToEnd = new Vector3(0f, -0.065f, -0.13f);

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
        [Tooltip("Stay where the first two touches were.")]
        [SerializeField] Transform[] _marks;

        Step _step;
        // What is being touched; null for the table in front of the seat.
        RealThingKind? _kind;
        // Stays until the new touches are good.
        RealThing _replaced;
        // The same two points again, because everything has moved.
        bool _findsAgain;
        RealEdge _edge;
        // Somebody with a very high seat pulls the trigger once more.
        bool _warned;
        Vector3 _first;
        Vector3 _second;
        float _satFor;
        bool _asksAboutLines;
        RealThing _asksAbout;

        // The player is comparing them with what they feel.
        public bool ShowsLines => _asksAboutLines && _prompt.IsOpen;

        // The only one to show, so that the player knows which one is meant.
        public RealThing AsksAbout => _asksAbout != null && _prompt.IsOpen ? _asksAbout : null;

        string Question => _furniture.Room.things.Count == 0 ? MatchQuestion : MatchAllQuestion;
        string[] Requests => RealThingWords.Requests(_kind ?? RealThingKind.Table);

        void OnDisable() => Go(Step.None);

        void Update()
        {
            if (!_prompt.IsOpen)
            {
                // The next question may be somebody else's.
                _asksAboutLines = false;
                _asksAbout = null;
            }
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
            _kind = null;
            Touch();
        }

        public void MeasureThing(RealThingKind kind)
        {
            _kind = kind;
            _replaced = null;
            Touch();
        }

        public void AskToRemove(RealThing thing)
        {
            Go(Step.None);
            _asksAboutLines = false;
            _prompt.Ask($"{RealThingWords.Describe(thing)}.\nRemove it?", ("Keep it", null), ("Remove", () => Remove(thing)));
            _asksAbout = thing;
        }

        public void Check()
        {
            Go(Step.None);
            AskAboutLines(Question, ("They match", Trust), ("Put them right", FindAgain), ("Not now", Trust));
        }

        public void Forget()
        {
            _furniture.Room.seat = null;
            _furniture.Room.table = null;
            _furniture.Apply();
        }

        void Remove(RealThing thing)
        {
            _furniture.Room.things.Remove(thing);
            _furniture.ApplyThings();
        }

        void Trust() => _furniture.IsDoubtful = false;

        void Touch()
        {
            _findsAgain = false;
            Ask(Step.FirstTouch, Requests[0]);
        }

        // Two touches put everything right, if there is something with two points to find.
        void FindAgain()
        {
            if (_furniture.Room.TryGetEdge(out _edge, out RealThing of))
            {
                _findsAgain = true;
                _kind = of?.kind;
                Ask(Step.FirstTouch, _kind == RealThingKind.Wall ? RealThingWords.SameWall : Requests[0]);
                _asksAbout = of;
            }
            else if (_furniture.HasSeat)
            {
                MeasureSeat();
            }
            else
            {
                _prompt.Ask(OnlyPoles, ("OK", null));
            }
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
                case Step.FirstTouch:
                    _first = touched;
                    Mark(0, touched);
                    Continue(Step.SecondTouch, Requests[1]);
                    break;
                case Step.SecondTouch:
                    _second = touched;
                    Mark(1, touched);
                    if (_findsAgain)
                        TakeMove();
                    else
                        Continue(Step.ThirdTouch, Requests[2]);
                    break;
                case Step.ThirdTouch:
                    if (_kind == null)
                        TakeTable(touched);
                    else
                        TakeThing(touched);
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
                AskAboutLines(Question, ("They match", null), ("Measure again", MeasureSeat));
        }

        void TakeTable(Vector3 back)
        {
            if (!RealTable.TryRead(_first, _second, back, out RealTable table))
            {
                Ask(Step.FirstTouch, RealThingWords.Warning(RealThingKind.Table));
                return;
            }
            _furniture.Room.SetTable(table);
            Finish();
            AskAboutLines($"Your table: {RealThingWords.Centimetres(table.width)} x {RealThingWords.Centimetres(table.depth)} cm, {RealThingWords.Centimetres(table.front.y)} cm high.\nDo the lines match it?",
                ("They match", null), ("Measure again", MeasureTable));
        }

        void TakeThing(Vector3 third)
        {
            if (!RealThing.TryRead(_kind.Value, _first, _second, third, _furniture.ToRoom(_head.position), out RealThing thing))
            {
                Ask(Step.FirstTouch, RealThingWords.Warning(_kind.Value));
                return;
            }
            Go(Step.None);
            _furniture.Room.things.Remove(_replaced);
            _furniture.Room.things.Add(thing);
            _furniture.ApplyThings();
            AskAboutLines(RealThingWords.Describe(thing) + ". Does it match?" + RealThingWords.Caution(thing), ("It matches", null), ("Measure again", () => MeasureAgain(thing)), ("Remove", () => Remove(thing)));
        }

        void MeasureAgain(RealThing thing)
        {
            _kind = thing.kind;
            _replaced = thing;
            Touch();
        }

        void TakeMove()
        {
            if (!_edge.TryFind(_first, _second, _furniture.ToRoom(_head.rotation), out Pose move))
            {
                RealThing asked = _asksAbout;
                Ask(Step.FirstTouch, OtherPlaceWarning);
                _asksAbout = asked;
                return;
            }
            float moved = Vector3.Distance(_edge.Middle, move.position + move.rotation * _edge.Middle);
            _furniture.Room.Move(move);
            Finish();
            AskAboutLines($"Put right by {RealThingWords.Centimetres(moved)} cm and {Quaternion.Angle(Quaternion.identity, move.rotation):0} degrees.\nDoes everything match now?",
                ("They match", null), ("Once more", FindAgain));
        }

        void Finish()
        {
            Go(Step.None);
            _furniture.Apply();
        }

        void Ask(Step step, string request)
        {
            Go(step);
            _asksAboutLines = false;
            _asksAbout = null;
            _prompt.Ask(request, ("Cancel", null));
        }

        void AskAboutLines(string question, params (string Label, System.Action Action)[] answers)
        {
            _asksAboutLines = true;
            _asksAbout = null;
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
            bool touches = step == Step.FirstTouch;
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
