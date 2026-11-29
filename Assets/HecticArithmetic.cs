using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using KModkit;
using Rnd = UnityEngine.Random;

public class HecticArithmetic : MonoBehaviour {

   public KMBombInfo Bomb;
   public KMAudio Audio;
   public AudioSource clockSFX;
   public KMSelectable clock;
   public KMSelectable[] operators;

   public Animator clockAnimation;
   public Renderer secondHand;
   private bool clockOn;
   private bool inputAllowed;

   public TextMesh targetText;
   public TextMesh[] numbers;
   public TextMesh[] boardWriting;

   private int targetNumber;
   private List<int> selectedNumbers = new List<int>();
   private List<int> usedOperators = new List<int>();
   private int latestNumber;
   private int equationsDone;

   static int ModuleIdCounter = 1;
   int ModuleId;
   private bool ModuleSolved;
   private bool autosolve;

   void Awake() {
      ModuleId = ModuleIdCounter++;
      foreach (KMSelectable operatorButton in operators) {
         operatorButton.OnInteract += delegate () { OperatorPress(operatorButton); return false; };
      }
      clock.OnInteract += delegate () { StartClock(); return false; };
   }

   void OperatorPress(KMSelectable operatorButton) {
      if (ModuleSolved || !inputAllowed)
         return;
      Audio.PlayGameSoundAtTransform(KMSoundOverride.SoundEffect.ButtonPress, operatorButton.transform);
      operatorButton.AddInteractionPunch();
      if (latestNumber == 5)
         return;
      for (int i = 0; i < 4; i++)
         if (operatorButton == operators[i]) {
            int[] usedNumbers = new int[2] {selectedNumbers[latestNumber], selectedNumbers[latestNumber + 1]};
            switch (i) {
               case 0:
                  if (usedNumbers[0] + usedNumbers[1] > 999) {
                     Debug.LogFormat("[Hectic Arithmetic #{0}] Calculation denied; {1} + {2} would yield a number greater than 999.", ModuleId, usedNumbers[0], usedNumbers[1]);
                     Audio.PlaySoundAtTransform("no", transform);
                     return;
                  }
                  selectedNumbers[latestNumber + 1] = usedNumbers[0] + usedNumbers[1];
                  selectedNumbers[latestNumber] = -1;
                  numbers[latestNumber + 1].text = selectedNumbers[latestNumber + 1].ToString();
                  numbers[latestNumber].text = "";
                  latestNumber++;
                  if (!autosolve)
                     Debug.LogFormat("[Hectic Arithmetic #{0}] Performed {1} + {2} which equals {3}.", ModuleId, usedNumbers[0], usedNumbers[1], usedNumbers[0] + usedNumbers[1]);
                  break;
               case 1:
                  if (usedNumbers[0] - usedNumbers[1] < 0) {
                     Debug.LogFormat("[Hectic Arithmetic #{0}] Calculation denied; {1} − {2} would yield a negative number.", ModuleId, usedNumbers[0], usedNumbers[1]);
                     Audio.PlaySoundAtTransform("no", transform);
                     return;
                  }
                  selectedNumbers[latestNumber + 1] = usedNumbers[0] - usedNumbers[1];
                  selectedNumbers[latestNumber] = -1;
                  numbers[latestNumber + 1].text = selectedNumbers[latestNumber + 1].ToString();
                  numbers[latestNumber].text = "";
                  latestNumber++;
                  if (!autosolve)
                     Debug.LogFormat("[Hectic Arithmetic #{0}] Performed {1} − {2} which equals {3}.", ModuleId, usedNumbers[0], usedNumbers[1], usedNumbers[0] - usedNumbers[1]);
                  break;
               case 2:
                  if (usedNumbers[0] * usedNumbers[1] > 999) {
                     Debug.LogFormat("[Hectic Arithmetic #{0}] Calculation denied; {1} × {2} would yield a number greater than 999.", ModuleId, usedNumbers[0], usedNumbers[1]);
                     Audio.PlaySoundAtTransform("no", transform);
                     return;
                  }
                  selectedNumbers[latestNumber + 1] = usedNumbers[0] * usedNumbers[1];
                  selectedNumbers[latestNumber] = -1;
                  numbers[latestNumber + 1].text = selectedNumbers[latestNumber + 1].ToString();
                  numbers[latestNumber].text = "";
                  latestNumber++;
                  if (!autosolve)
                     Debug.LogFormat("[Hectic Arithmetic #{0}] Performed {1} × {2} which equals {3}.", ModuleId, usedNumbers[0], usedNumbers[1], usedNumbers[0] * usedNumbers[1]);
                  break;
               case 3:
                  if (usedNumbers[0] % usedNumbers[1] != 0) {
                     Debug.LogFormat("[Hectic Arithmetic #{0}] Calculation denied; {1} ÷ {2} would yield a non-integer.", ModuleId, usedNumbers[0], usedNumbers[1]);
                     Audio.PlaySoundAtTransform("no", transform);
                     return;
                  }
                  selectedNumbers[latestNumber + 1] = usedNumbers[0] / usedNumbers[1];
                  selectedNumbers[latestNumber] = -1;
                  numbers[latestNumber + 1].text = selectedNumbers[latestNumber + 1].ToString();
                  numbers[latestNumber].text = "";
                  latestNumber++;
                  if (!autosolve)
                     Debug.LogFormat("[Hectic Arithmetic #{0}] Performed {1} ÷ {2} which equals {3}.", ModuleId, usedNumbers[0], usedNumbers[1], usedNumbers[0] - usedNumbers[1]);
                  break;
            }
            boardWriting[equationsDone].text = usedNumbers[0] + " " + new[] {"+", "−", "×", "÷"}[i] + " " + usedNumbers[1] + " = " + selectedNumbers[latestNumber];
            equationsDone++;
            if (latestNumber == 5 && selectedNumbers[5] == targetNumber) {
               if (!autosolve)
                  Debug.LogFormat("[Hectic Arithmetic #{0}] You have made {1}. Module solved.", ModuleId, targetNumber);
               Solve();
            }
            break;
         }
   }

   void Start() {
      Generate();
   }

   void Generate() {
      for (int i = 0; i < 6; i++)
         numbers[i].text = "";
      targetText.text = "";
      selectedNumbers.Clear();
      usedOperators.Clear();
      latestNumber = 0;
      equationsDone = 0;
      foreach (TextMesh equation in boardWriting)
         equation.text = "";
      for (int i = 0; i < 6; i++)
         selectedNumbers.Add(Rnd.Range(1, 21));
      targetNumber = selectedNumbers[0];
      Debug.LogFormat("[Hectic Arithmetic #{0}] The selected numbers are: {1}.", ModuleId, selectedNumbers.Join("; "));
      for (int i = 1; i < 6; i++) {
         List<int> eligibleOperators = new List<int> {0, 1, 2, 3};
         if (targetNumber + selectedNumbers[i] > 99)
            eligibleOperators.Remove(0);
         if (targetNumber - selectedNumbers[i] < 0)
            eligibleOperators.Remove(1);
         if (targetNumber * selectedNumbers[i] > 99)
            eligibleOperators.Remove(2);
         if (targetNumber % selectedNumbers[i] != 0)
            eligibleOperators.Remove(3);
         usedOperators.Add(eligibleOperators[Rnd.Range(0, eligibleOperators.Count)]);
         switch (usedOperators[i - 1]) {
            case 0: targetNumber += selectedNumbers[i]; break;
            case 1: targetNumber -= selectedNumbers[i]; break;
            case 2: targetNumber *= selectedNumbers[i]; break;
            case 3: targetNumber /= selectedNumbers[i]; break;
         }
      }
      Debug.LogFormat("[Hectic Arithmetic #{0}] The module chose the operators: {1}", ModuleId, usedOperators.Select(o => new[] {"+", "−", "×", "÷"}[o]).Join(", "));
      Debug.LogFormat("[Hectic Arithmetic #{0}] This results in a target number of {1}.", ModuleId, targetNumber);
   }

   void Solve() {
      ModuleSolved = true;
      GetComponent<KMBombModule>().HandlePass();
      clockAnimation.enabled = false;
      clockSFX.Stop();
      Audio.PlaySoundAtTransform("notABellAtAll", transform);
   }

   void Strike() {
      GetComponent<KMBombModule>().HandleStrike();
   }

   void StartClock() {
      if (!clockOn) {
         GetComponent<KMAudio>().PlayGameSoundAtTransform(KMSoundOverride.SoundEffect.ButtonPress, transform);
         clock.AddInteractionPunch();
         StartCoroutine(clockRoutine());
         clockOn = true;
         if (!autosolve)
            Debug.LogFormat("[Hectic Arithmetic #{0}] Here's the countdown clock...", ModuleId);
      } else {
         return;
      }
   }

   IEnumerator clockRoutine() {
      clockSFX.Play();
      targetText.text = "";
      for (int i = 0; i < 6; i++) {
         yield return new WaitForSeconds(0.11f);
         numbers[i].text = selectedNumbers[i].ToString();
         var duration = 0.2f;
         var elapsed = 0f;
         while (elapsed < duration) {
            numbers[i].transform.localScale = new Vector3(Mathf.Lerp(0f, .2902f, elapsed / duration), Mathf.Lerp(0f, .646877f, elapsed / duration), 100f);
            yield return null;
            elapsed += Time.deltaTime;
         }
         elapsed = 0f;
         duration = 0.15f;
         while (elapsed < duration) {
            numbers[i].transform.localScale = new Vector3(Mathf.Lerp(.2902f, .252344f, elapsed / duration), Mathf.Lerp(.646877f, .562502f, elapsed / duration), 100f);
            yield return null;
            elapsed += Time.deltaTime;
         }
         numbers[i].transform.localScale = new Vector3(0.252344f, 0.5625019f, 100f);
      }
      clockAnimation.SetBool("clockOn", true);
      for (int i = 0; i < 2; i++) {
         targetText.text = new[] {"G", "GO"}[i];
         yield return new WaitForSeconds(0.5f);
      }
      clockAnimation.SetBool("clockOn", false);
      targetText.text = targetNumber.ToString();
      inputAllowed = true;
      yield return new WaitForSeconds(30f);
      if (!ModuleSolved) {
         if (equationsDone > 0) {
            Strike();
            Debug.LogFormat("[Hectic Arithmetic #{0}] Strike! You have run out of time.", ModuleId);
         } else
            Debug.LogFormat("[Hectic Arithmetic #{0}] You have run out of time, but you did not press anything.", ModuleId);
         Generate();
         clockAnimation.SetBool("restart", true);
         clockOn = false;
         inputAllowed = false;
         yield return new WaitForSeconds(2f);
         clockAnimation.SetBool("restart", false);
      }
   }

   // Code modified from Countdown
#pragma warning disable 414
   private readonly string TwitchHelpMessage = @"Use '!{0} activate' or '!{0} go' to start the clock, then '!{0} * /' to input operators. Operators are chainable using spaces.";
#pragma warning restore 414

   IEnumerator ProcessTwitchCommand(string Command) {
      Match mt;
      String errorStr;
      List<string> cmds = Command.Split(' ').ToList();
      bool anyCommandValid = false;
      foreach (string cmd in cmds) {
         if (Regex.IsMatch(cmd, @"^\s*(?:press|select)?\s*(?:activate|go|start|clock)\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)) {
            yield return null;
            if (clockOn)
               continue;
            yield return "strike";
            clock.OnInteract();
            anyCommandValid = true;
            yield break;
         } else if ((mt = Regex.Match(cmd, @"^\s*([+\-*×x/÷])\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)).Success) {
            string operatorTx = mt.Groups[1].ToString();
            KMSelectable operSel = null;
            if (!clockOn || !inputAllowed) {
               yield return "sendtochaterror The clock hasn't been started! You need to do that first.";
               yield break;
            }
            switch (operatorTx) {
               case "+": operSel = operators[0]; break;
               case "-": operSel = operators[1]; break;
               case "/": case "÷": operSel = operators[3]; break;
               default: operSel = operators[2]; break;
            }
            operSel.OnInteract();
         } else {
            if (anyCommandValid) {
               errorStr = String.Format("sendtochaterror I don't recognize '{0}'. Stopped at that point.", cmd);
               yield return errorStr;
            }
            yield break;
         }
         anyCommandValid = true;
         yield return new WaitForSeconds(0.25f);
      }
      yield break;
   }

   IEnumerator TwitchHandleForcedSolve() {
      autosolve = true;
      Debug.LogFormat("[Hectic Arithmetic #{0}] Autosolved by Twitch Plays.", ModuleId);
      if (latestNumber == 0) {
         if (!clockOn) {
            clock.OnInteract();
            yield return new WaitForSeconds(4f);
         }
         for (int i = 0; i < 5; i++) {
            operators[usedOperators[i]].OnInteract();
            yield return new WaitForSeconds(0.5f);
         }
      } else {
         if (clockOn) {
            for (int i = 0; i < 5; i++)
               numbers[i].text = "";
            numbers[5].text = targetNumber.ToString();
         }
         ModuleSolved = true;
         GetComponent<KMBombModule>().HandlePass();
         clockAnimation.enabled = false;
         clockSFX.Stop();
         Audio.PlaySoundAtTransform("notABellAtAll", transform);
      }
      yield return null;
   }
}
