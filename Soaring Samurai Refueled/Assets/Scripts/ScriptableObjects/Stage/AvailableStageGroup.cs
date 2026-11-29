using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static StageDataManager;

[CreateAssetMenu(fileName = "AvailableStageGroup", menuName = "Scripts/ScriptableObjects/Stage/AvailableStageGroup")]
public class AvailableStageGroup : ScriptableObject
{
    public List<StageInfo> mAvailableStages = new List<StageInfo>();
}
