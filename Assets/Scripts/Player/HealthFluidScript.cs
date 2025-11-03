using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

public class HealthFluidScript : MonoBehaviour
{
    public static HealthFluidScript instance;
    private Animator anim;
    public bool isMoving = false;
    public FluidLevel currentFluidLevel;
    public float fluidAmount = 0f; // Current amount of fluid
    public float maxFluidAmount = 100f; // Maximum capacity of the container
    
    public int spritePerFrame = 5;
    public bool loop = true;
    public bool destroyOnEnd = false;

    public List<GameObject> hearts = new();
    public List<GameObject> activeHearts  = new();
    private List<GameObject> deactiveHearts = new();

    [SerializeField] private GameObject heartPrefab;
    [SerializeField] private Transform startPos;
    [SerializeField] private GameObject Eyes;

    private Animator eyeAnimator;

    public int heartCount;
    private Player player;
    private Coroutine delayHeartSpawn;

    private Coroutine healHearts;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    

    // Update is called once per frame
    private void Start()
    {
        if (instance == null)
        {
            instance = this;
        }
        anim = GetComponent<Animator>();
        player = FindObjectOfType<Player>();
        currentFluidLevel = FluidLevel.None;
        if (heartCount > 0)
        {
            ResetHearts();
        }

        eyeAnimator = Eyes.GetComponent<Animator>();
    }

    public void ResetHearts()
    {
        foreach (var heart in hearts)
        {
            Destroy(heart);
        }
        foreach (var heart in activeHearts)
        {
            Destroy(heart);
        }
        foreach (var heart in deactiveHearts)
        {
            Destroy(heart);
        }
        hearts.Clear();
        activeHearts.Clear();
        deactiveHearts.Clear();
        delayHeartSpawn = StartCoroutine(DelayAddHearts(0.1f, heartCount, true));
    }
    
    public void Heal(int heal_number = 2)
    {
        if (activeHearts.Count >= hearts.Count)
        {
            return;
        }
        if (fluidAmount < 100f)
        {
            return;
        }
        if (healHearts != null)
        {
            StopCoroutine(healHearts);
        }
        healHearts = StartCoroutine(HeartHealWithDelay(0.1f, heal_number));
        IncreaseFluidAmount(-100f);
    }

    public void Hit(int damage_number = 1)
    {
        for (var i = 0; i < damage_number; i++)
        {
            activeHearts[activeHearts.Count-1].transform.GetChild(0).GetChild(0).gameObject.SetActive(false);
            deactiveHearts.Add(activeHearts[activeHearts.Count-1]);
            activeHearts.RemoveAt(activeHearts.Count-1);
            if (activeHearts.Count == 0)
            {
                player.Die();
                RumbleManager.instance.Rumble(1f, 1f, 1.8f);
            }
        }
    }
        

    private IEnumerator HeartHealWithDelay(float delay, int amount)
    {
        var index = 0;
        while (index < amount)
        {
            if (deactiveHearts.Count > 0)
            {
                deactiveHearts[deactiveHearts.Count-1].transform.GetChild(0).GetChild(0).gameObject.SetActive(true);
                activeHearts.Add(deactiveHearts[deactiveHearts.Count-1]);
                deactiveHearts.RemoveAt(deactiveHearts.Count-1);
                
            }
            index++;
            RumbleManager.instance.Rumble(Random.Range(0.25f, 0.5f), Random.Range(0.25f, 0.5f), 0.1f);
            yield return new WaitForSeconds(delay);
        }
    }
    
    private IEnumerator DelayAddHearts(float delay, int amount, bool firstTime)
    {
        var index = 0;
        while (index < amount)
        {
            if (firstTime)
            {
                var newHeart = Instantiate(heartPrefab, startPos.position, Quaternion.identity, startPos.parent);
                hearts.Add(newHeart);
                activeHearts.Add(newHeart);
                firstTime = false;
                RumbleManager.instance.Rumble(Random.Range(0.25f, 0.5f), Random.Range(0.25f, 0.5f), 0.1f);
                yield return new WaitForSeconds(delay);
            }
            else 
            {
                var newHeart = Instantiate(heartPrefab, hearts[^1].transform.position + new Vector3(heartPrefab.GetComponent<RectTransform>().rect.width, 0, 0), Quaternion.identity, startPos.parent);
                hearts.Add(newHeart);
                activeHearts.Add(newHeart);
                RumbleManager.instance.Rumble(Random.Range(0.25f, 0.5f), Random.Range(0.25f, 0.5f), 0.1f);
                yield return new WaitForSeconds(delay);
            }
            index++;
        }

    }

    public void IncreaseFluidAmount(float amount)
    {
        fluidAmount += amount;
        if (fluidAmount > maxFluidAmount)
        {
            fluidAmount = maxFluidAmount;
        }
        if (fluidAmount < 0f)
        {
            fluidAmount = 0f;
        }
        var fraction = fluidAmount / maxFluidAmount;
        if (fraction == 0f)
        {
            currentFluidLevel = FluidLevel.None;
        }
        else if (fraction > 0f && fraction <= 1f/6f)
        {
            currentFluidLevel = FluidLevel.OneSixth;
        }
        else if (fraction > 1f/6f && fraction <= 2f/6f)
        {
            currentFluidLevel = FluidLevel.TwoSixths;
        }
        else if (fraction > 2f/6f && fraction <= 3f/6f)
        {
            currentFluidLevel = FluidLevel.ThreeSixths;
        }
        else if (fraction > 3f/6f && fraction <= 4f/6f)
        {
            currentFluidLevel = FluidLevel.FourSixths;
        }
        else if (fraction > 4f/6f && fraction <= 5f/6f)
        {
            currentFluidLevel = FluidLevel.FiveSixths;
        }
        else if (fraction > 5f/6f && fraction <= 1f)
        {
            if (fluidAmount != maxFluidAmount)
                currentFluidLevel = FluidLevel.FiveSixths;
            else
            {
                currentFluidLevel = FluidLevel.Full;
                if (currentFluidLevel == FluidLevel.Full)
                {
                    eyeAnimator.SetTrigger("Appear");
                }
            }
                
        }
    }
    


    private void Update()
    {
        switch (currentFluidLevel)
        {
            case FluidLevel.None:
                eyeAnimator.SetTrigger("Disappear");
                anim.SetBool("0_6", true);
                anim.SetBool("1_6", false);
                anim.SetBool("2_6", false);
                anim.SetBool("3_6", false);
                anim.SetBool("4_6", false);
                anim.SetBool("5_6", false);
                anim.SetBool("6_6", false);
                break;
            case FluidLevel.OneSixth:
                anim.SetBool("1_6", true);
                // set all others to false
                anim.SetBool("0_6", false);
                anim.SetBool("2_6", false);
                anim.SetBool("3_6", false);
                anim.SetBool("4_6", false);
                anim.SetBool("5_6", false);
                anim.SetBool("6_6", false);
                break;
            case FluidLevel.TwoSixths:
                anim.SetBool("2_6", true);
                anim.SetBool("1_6", false);
                anim.SetBool("0_6", false);
                anim.SetBool("3_6", false);
                anim.SetBool("4_6", false);
                anim.SetBool("5_6", false);
                anim.SetBool("6_6", false);
                break;
            case FluidLevel.ThreeSixths:
                anim.SetBool("3_6", true);
                anim.SetBool("2_6", false);
                anim.SetBool("1_6", false);
                anim.SetBool("0_6", false);
                anim.SetBool("4_6", false);
                anim.SetBool("5_6", false);
                anim.SetBool("6_6", false);
                break;
            case FluidLevel.FourSixths:
                anim.SetBool("4_6", true);
                anim.SetBool("3_6", false);
                anim.SetBool("2_6", false);
                anim.SetBool("1_6", false);
                anim.SetBool("0_6", false);
                anim.SetBool("5_6", false);
                anim.SetBool("6_6", false);
                break;
            case FluidLevel.FiveSixths:
                anim.SetBool("5_6", true);
                anim.SetBool("4_6", false);
                anim.SetBool("3_6", false);
                anim.SetBool("2_6", false);
                anim.SetBool("1_6", false);
                anim.SetBool("0_6", false);
                anim.SetBool("6_6", false);
                break;
            case FluidLevel.Full:
                anim.SetBool("6_6", true);
                anim.SetBool("5_6", false);
                anim.SetBool("4_6", false);
                anim.SetBool("3_6", false);
                anim.SetBool("2_6", false);
                anim.SetBool("1_6", false);
                anim.SetBool("0_6", false);
                break;
        }
        {
            
        }
    }
    public enum FluidLevel
    {
        None,
        OneSixth,
        TwoSixths,
        ThreeSixths,
        FourSixths,
        FiveSixths,
        Full
    }
}
