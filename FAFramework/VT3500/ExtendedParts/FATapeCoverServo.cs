using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using FALibrary.Part.MMCPart;
using FALibrary.Sequence;
using FALibrary.Utility;
using FALibrary.Part;
using FALibrary;
using FALibrary.Alarm;

namespace FAFramework.VT3500.ExtendedParts
{
    public class FATapeCoverServo : FAMMCPart
    {

        #region Positions

        #endregion

        //[FAAttribute("Position")]
        //public FAMMCPosition Test1 { get; set; }

        //[FAAttribute("Position")]
        //public FAMMCPosition Test2 { get; set; }

        #region Actions
        [FAAttribute("Action")]
        public FAPartAction MoveTest1 { get; private set; }
        [FAAttribute("Action")]
        public FAPartAction MoveTest2 { get; private set; }
        #endregion

        #region Alarms
        //[FAAttribute("Alarm")]
        //[FAPropertyAttribute]
        //public int AlarmFailedMoveTest1 { get; set; }
        //[FAAttribute("Alarm")]
        //[FAPropertyAttribute]
        //public int AlarmFailedMoveTest2 { get; set; }
        #endregion

        public FATapeCoverServo(FASequenceManager aSequenceManager)
            : base(aSequenceManager)
        {
            //MoveTest1 = CreateAction(aSequenceManager);
            //MoveTest2 = CreateAction(aSequenceManager);
        }

        private FAPartAction CreateAction(FASequenceManager aSequenceManager)
        {
            var action = new FAPartAction();
            action.CreateSequence(aSequenceManager);
            return action;
        }

        private void MakeSequence(FAMMCPosition position, FAPartAction action, FALibrary.Utility.FATime time, string alarmPropertyName)
        {
            PositionUtility obj = new PositionUtility();
            obj.Part = this;
            obj.Position = position;
            obj.PartAction = action;
            obj.Timeout = time;
            obj.AlarmPropertyName = alarmPropertyName;
            obj.Initialize();

        }

        public override void LoadParameters(System.Xml.Linq.XElement xml)
        {
            base.LoadParameters(xml);

            MakeAllSequences();
        }
        private void MakeAllSequences()
        {
            //MakeSequence(Test1, MoveTest1, MoveToPosTimeout, nameof(AlarmFailedMoveTest1));
            //MakeSequence(Test2, MoveTest2, MoveToPosTimeout, nameof(AlarmFailedMoveTest2));
        }
    }
}