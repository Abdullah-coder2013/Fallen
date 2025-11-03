using System;
using UnityEngine;
using Object = UnityEngine.Object;

public class Checkpoint : MonoBehaviour
{
    private Player player;
    private bool ShowingSigns = false;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
     player =  Object.FindFirstObjectByType<Player>();
     player.CheckpointReached += CheckPoint;
     player.CheckpointWanted += WantCheckpoint;
     player.CheckpointLeft += PlayerOnCheckpointLeft;
    }

    private void PlayerOnCheckpointLeft(object sender, EventArgs e)
    {
        ShowingSigns = false;
    }

    private void CheckPoint(object sender, EventArgs args)
    {
        ShowingSigns = true;
    }
    private void WantCheckpoint(object sender, EventArgs args)
    {
        if (ShowingSigns)
        {
            var vector3 = player.transform.GetChild(0).transform.position;
            vector3.x = transform.position.x;
            player.transform.GetChild(0).transform.position = vector3;
            player.gameObject.transform.GetChild(0).gameObject.GetComponent<Animator>().SetTrigger("Checkpoint");
            StartCoroutine(player.CheckpointSlam());
            player.onCheckpoint = true;
            HealthFluidScript.instance.ResetHearts();
            player.respawnPoint = transform.position;
            ShowingSigns = false;
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (ShowingSigns)
        {
            transform.GetChild(0).gameObject.SetActive(true);
        }
        else
        {
            // hide sign to player
           transform.GetChild(0).gameObject.SetActive(false);
        }
    }
}
