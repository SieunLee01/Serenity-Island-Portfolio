using System.Collections.Generic;

public static class InspectDatabase
{
    public static List<DialogueItem> GetInspectScript(string inspectKey)
    {
        switch (inspectKey)
        {
            case "Desk-1":
                return new List<DialogueItem>
                {
                    new DialogueItem(" ", "오래된 나무 책상이다. 서랍 구석에 먼지가 자욱하게 쌓여 있다.")
                };

            case "Bookshelf-1":
                return new List<DialogueItem>
                {
                    new DialogueItem(" ", "책들이 쌓여 있다. 책 사이에 뭔가를 꺼내볼 수 있을 것 같다.")
                };

            case "Shelf-1":
                return new List<DialogueItem>
                {
                    new DialogueItem(" ", "뭔가 어울리지 않는 느낌이다.")
                };

            case "Chest-1":
                return new List<DialogueItem>
                {
                    new DialogueItem(" ", "보물상자? 뒤에 저건 뭐지?")
                };

            case "Desk-2":
                return new List<DialogueItem>
                {
                    new DialogueItem(" ", "낡은 책상.. 원래 이렇게 낡은 책상이었나?")
                };

            case "Broken-1":
                return new List<DialogueItem>
                {
                    new DialogueItem(" ", "왜 이렇게 지저분한거지?")
                };

            case "Broken-2":
                return new List<DialogueItem>
                {
                    new DialogueItem(" ", "부서진 상자들.. 왜 이렇게 너저분하지?")
                };

            case "Candle-1":
                return new List<DialogueItem>
                {
                    new DialogueItem(" ", "풀 사이에 뭔가 반짝이는게 보인다.")
                };

            case "Ship-1":
                return new List<DialogueItem>
                {
                    new DialogueItem(" ", "부서진 배.. 고치면 탈 수 있을지도?")
                };
         


            default:
                return new List<DialogueItem>
                {
                    new DialogueItem("시스템", "특별한 점을 찾지 못했다.")
                };
        }
    }
}