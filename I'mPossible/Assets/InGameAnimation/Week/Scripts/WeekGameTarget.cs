// SCENE 4 "Review Week": marks one of our desk things as clickable (the team's stamps keep their own S1WorldTarget).
// See WeekGame.cs.
using UnityEngine;

// New kinds go at the end: the scene stores the number.
// Calendar is not used any more: the planner left the desk on 2026-11-16 and is only the week card on the screen.
public enum WeekTargetKind { None, Letter, Napkin, Memo, Calendar, Cup, Crane, Phone, Lamp, BasketNote, LunchNote, CupNote, EncourageNote, DayProp,
    ColdNote, Clock, Pen, Counter }

[DisallowMultipleComponent]
public sealed class WeekGameTarget : MonoBehaviour
{
    public WeekTargetKind kind;
    [Tooltip("Which one, when there are several of a kind (Emilia's encouragement notes: 0 to 4)")] public int index;
}
