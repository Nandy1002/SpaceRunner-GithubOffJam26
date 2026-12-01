using UnityEngine;

namespace SpaceRunner.Campaign
{
    // Marks UI built by the station-placard pass. Older art passes skip anything carrying it,
    // so re-running them cannot restyle this interface.
    public sealed class PlacardStyled : MonoBehaviour { }
}
