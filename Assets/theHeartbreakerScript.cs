using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using KModkit;

public class theHeartbreakerScript: MonoBehaviour {
	//Setup
		public KMAudio Audio;
		public KMBombInfo bomb;
		public KMBombModule module;

		static int moduleIdCounter = 1;
		int moduleId;
		private bool moduleSolved = false;
		public KMSelectable[] buttons;

		public List<int> cardNumbers = new List<int> {1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24};
		public TextMesh[] textNumbers;
		public int randomNumber;
		private bool firstClick = true;
		public Color originalColor;

		//Replicated from GS Swapsies:
		private int GapPos = 24;
		private bool isAnimating, isActive;
		private bool IsMoveValid(int pos, int rows = 5, int cols = 5)
    {
        var posX = pos % 5;
        var posY = pos / 5;

        var gapX = GapPos % 5;
        var gapY = GapPos / 5;

        return (Mathf.Abs(posX - gapX) == 1 && posY == gapY) || (Mathf.Abs(posY - gapY) == 1 && posX == gapX);
    }
		 private Vector3 GetTileLocation(int pos, int rows = 5, int cols = 5, float tileGap = 0.02f)
    {
        return new Vector3(tileGap * ((pos % cols) - 1), 0, tileGap * (rows - (pos / rows) - 2));
    }
		//End of GS Declare

		void Awake(){
			moduleId = moduleIdCounter++;
			foreach (KMSelectable button in buttons) {
			KMSelectable pressedButton = button;
			button.OnInteract += delegate () {if (!isAnimating) buttonPress(pressedButton, Array.IndexOf(buttons, pressedButton)); return false;};
			//button.OnInteract += delegate () { buttonPress(pressedButton); return false; };
			}
		}

		void Start(){
			for (int i = 0; i < textNumbers.Length; i++){
				randomNumber = UnityEngine.Random.Range(0,cardNumbers.Count);
				textNumbers[i].text = cardNumbers[randomNumber].ToString();
				cardNumbers.Remove(cardNumbers[randomNumber]);
			}
		}

		void buttonPress(KMSelectable button, int pos){
			button.AddInteractionPunch();
			if (moduleSolved){
				return;
			}
			if (firstClick == false){
				//GS Swapsies Pt. 2
				var slotPos = pos;
				if (IsMoveValid(slotPos)){
					Audio.PlaySoundAtTransform("tile", button.transform);
					StartCoroutine(MoveTile(pos, slotPos, GetTileLocation(slotPos), GetTileLocation(GapPos)));
				}
				else {
				
				Audio.PlaySoundAtTransform("buzzer", button.transform);
				}
				
			}
			if (firstClick){
				firstClick = false;
				StartCoroutine(fadeText());
			}
			//End of GS
		}
			//Start GS Arrange
		void ArrangeTiles(int gap, float tileGap = 0.02f){
			for (int i = 0; i < buttons.Length + 1; i++)
			{
				if (i == gap)
					continue;
				if (i < gap)
					buttons[i].transform.localPosition = GetTileLocation(i);
				else
					buttons[i].transform.localPosition = GetTileLocation(i);
			}
			GapPos = gap;
		}
			//End GS Arrange

		public IEnumerator fadeText(){
			for (int i = 0; i < textNumbers.Length; i++){
				Color orignalColor = textNumbers[i].color;
				float elapsedTime = 0f;

				while (elapsedTime < 0.1f){
					//https://www.youtube.com/watch?v=WiUUW9RSa5Yv I think I deadass forgot.
					elapsedTime += Time.deltaTime;
					 float newAlpha = Mathf.Lerp(originalColor.a, 0f, elapsedTime / 0.5f);
            		textNumbers[i].color = new Color(originalColor.r, originalColor.g, originalColor.b, newAlpha);
					yield return null;
				}
			}
		}
		//GS MoveTile
		private IEnumerator MoveTile(int pos, int slotPos, Vector3 start, Vector3 end){
			Debug.Log("Finished :D");
			isAnimating = true;
			buttons[pos].transform.localPosition = start;
			
			float elapsedTime = 0f; 
			while (elapsedTime < 0.1f){
				buttons[pos].transform.localPosition = Vector3.Lerp(start, end, elapsedTime / 0.1f);
				yield return null;
				elapsedTime += Time.deltaTime;
			}
			buttons[pos].transform.localPosition = end;
			isAnimating = false;
		}
		//End GS MoveTile
}
