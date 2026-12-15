using System.Collections.Generic;
using UnityEngine;

// 대사 한 줄의 구조를 정의하는 클래스
[System.Serializable]
public class DialogueItem
{
    public string speakerName;           // 화자 이름
    public string sentence;              // 대사 내용
    public ChoiceSetData linkedChoice;   // 이 대사 끝에 나올 선택지 (없으면 null)
    public bool triggerCheckpoint; // 이 대사 끝에 체크포인트를 띄울지 여부

    public DialogueItem(string name, string text, ChoiceSetData choice = null, bool checkpoint = false)
    {
        speakerName = name;
        sentence = text;
        linkedChoice = choice;
        triggerCheckpoint = checkpoint;
    }
}

public static class DialogueDatabase
{
    // 이름표(Key)를 통해 원하는 대사 목록을 꺼내 쓸 수 있는 대사집
    public static List<DialogueItem> GetDialogueScript(string scriptKey)
    {
        switch (scriptKey)
        {
            case "Chapter1_Intro":
                return new List<DialogueItem>
                { 
                    new DialogueItem("", "따뜻한 햇빛과 잔잔한 바람. 눈앞에는 푸른 바다와 작은 부두가 펼쳐져 있다."),
                    new DialogueItem("{PLAYER}", "... 여긴 어디지?"),
                    new DialogueItem("{PLAYER}", "분명 방금 전까지 책을 읽고 있었는데...."),
                    new DialogueItem("{PLAYER}", "이 풍경은 방금 그 동화책이랑 놀라울만큼 닮아있어.."),
                    new DialogueItem("사라", "선장님! 드디어 돌아오셨네요!"),
                    new DialogueItem("{PLAYER}", "'어 이 사람은 동화책에서 봤던.. 사라?'"),
                    new DialogueItem("다희", "선장님 어서 오세요!"),
                    new DialogueItem("{PLAYER}", "'음? 이 사람은 누구지..?'"),
                    new DialogueItem("사라", "다희야! 마침 나왔구나,"),
                    new DialogueItem("다희", "응, 재료 구하러 나가는 참이었지"),
                    new DialogueItem("사라", "그렇구나, 선장님?"),
                    new DialogueItem("사라", "무슨 생각을 그렇게 하세요? 혹시 어디 불편하신 곳이라도 있으세요?"),
                    new DialogueItem("다희", "저는 일정이 있어서 먼저 가볼게요!"),
                    new DialogueItem("다희퇴장", "다희가 바쁜듯 급하게 떠났다"),
                    new DialogueItem("{PLAYER}", "네..? 아 괜찮아요.."),
                    new DialogueItem("사라", "하하, 다행이에요. 오랜만에 돌아오셨으니까요."),
                    new DialogueItem("사라", "필요한게 있으시면 또 불러주세요."),
                    new DialogueItem("{PLAYER}", "'오랜만에 돌아왔나고..?'"),
                    new DialogueItem("{PLAYER}", "'왜 나를 선장이라 부르는거지? 이곳의 나는 선장인건가?'"),
                    new DialogueItem("{PLAYER}", "'사라는 정말 나를 알고 있는 것처럼 행동하고있어..'"),
                    new DialogueItem("사라", "참,  선장님이 가기 전에 잃어버리신 수첩이요, 제가 따로 챙겨뒀어요."),
                    new DialogueItem("{PLAYER}", "수첩..?"),
                    new DialogueItem("{PLAYER}", "아.. 고마워, 잘 보관해둘게."),
                    new DialogueItem("{PLAYER}", "'혹시 지금 끔을 꾸고 있는건가?'"),
                    new DialogueItem("{PLAYER}", "'내가 정말 동화 속에 들어온거야? 대체 무슨일이 일어나고 있는거지?'")
                };

            case "Chapter1_Event":
                return new List<DialogueItem>
                {
                    new DialogueItem("사라", "그런데 선장님, 이번 항해는 어땠나요?"),
                    new DialogueItem("사라", "오랜만에 돌아오셨으니 들려주실 이야기가 많을 것 같아요!"),
                    new DialogueItem("{PLAYER}", "이번 항해..?"),
                    new DialogueItem("{PLAYER}", "'동화책 내용을 제외 하고는 아는게 없어..'"),
                    new DialogueItem("{PLAYER}", "'일단.. 진짜 선장처럼 반응해보자.'", Resources.Load<ChoiceSetData>("ChoiceData/Sara-Choice-1"))
                };
                


            // [분기 A] 0번 선택지를 골랐을 때 이어지는 대사
            case "Route_A1": //이번에 사라 주려고 생선 많이 잡아 왔어
                return new List<DialogueItem>
                {
                    new DialogueItem("사라", "윽?! 생선이요?"),
                    new DialogueItem(" ", "사라는 곤란한 표정을 지었다."),
                    new DialogueItem("{PLAYER}", "미안, 장난이었어.."),
                    new DialogueItem("사라", "저 생선 싫어하는거 아시면서.."),
                    new DialogueItem("{PLAYER}", "사라가 생선을 싫어했나..?")
                };

            // [분기 B] 1번 선택지를 골랐을 때 이어지는 대사
            case "Route_B1": //이번 항해는 조금 힘들었어. 아무래도 피로가 쌓였나봐
                return new List<DialogueItem>
                {
                    new DialogueItem("사라", "그러셨군요. 오늘은 푹 쉬시는 게 좋겠어요."),
                    new DialogueItem("사라", "무리하지 마세요, 선장님..")
                };

            // [분기 C] 2번 선택지를 골랐을 때 이어지는 대사
            case "Route_C1": //매번 나가던 바다였는데 뭘…별일 없었어. 네가 보고 싶었지
                return new List<DialogueItem>
                {
                    new DialogueItem("사라", "....정말요?"),
                    new DialogueItem("", "사라는 잠시 놀란 듯 눈을 깜빡이다가 기쁜 듯 웃는다."),
                    new DialogueItem("사라", "하하, 저도 선장님이 보고싶었어요.")
                };

            case "Chapter1_Next":
                return new List<DialogueItem>
                {
                    new DialogueItem("사라", "사실 선장님이 안 계시는 동안 조금 허전했었어요."),
                    new DialogueItem("사라", "그래서 무슨 할 일 없을까 생각하다가…"),
                    new DialogueItem("사라", "섬의 분위기를 조금 바꾸고자 꾸미고 있는 중이었어요."),
                    new DialogueItem("{PLAYER}", "그래?"),
                    new DialogueItem("사라", "네. 며칠 뒤에 축제도 열릴 예정이니까요."),
                    new DialogueItem("{PLAYER}", "'축제라.. 원래 그런게 있었나? 잘 기억나지 않네..'"),
                    new DialogueItem("사라", " 사람들이 좋아해 줬으면 좋겠어요."),
                    new DialogueItem("사라", "선장님은 어떤 거 같으세요? 섬 분위기가 마음에 드시나요?",Resources.Load<ChoiceSetData>("ChoiceData/Sara-Choice-2"))
                };

            case "Route_A1-1": //음…… 전이 더 나았던 것 같은데?
                return new List<DialogueItem>
                {
                    new DialogueItem("사라", "아.... 그러셨구나."),
                    new DialogueItem("사라", "그래도 아직 시간이 있으니까요.."),
                    new DialogueItem("사라", " 더 예쁘게 꾸며 볼게요!")
                };

            case "Route_B1-1": //오, 축제도 열리는구나. 기대되네.
                return new List<DialogueItem>
                {
                    new DialogueItem("사라", "후후, 그렇죠?"),
                    new DialogueItem("사라", "선장님도 분명 즐거우실거예요."),
                    new DialogueItem("사라", "그때까지 더 열심히 준비해 둘게요!")
                };


            case "Route_C1-1": //와, 네가 직접 꾸민 거야? 정말 예쁘다
                return new List<DialogueItem>
                {
                    new DialogueItem("사라", "정말요? 다행이다!"),
                    new DialogueItem(" ", "사라가 활짝 웃는다."),
                    new DialogueItem("사라", "선장님이 그렇게 말씀해 주시니 힘이나요!"),
                    new DialogueItem("사라", " 더 예쁘게 꾸며 볼게요!")
                };

            case "Chapter1_End":
                return new List<DialogueItem>
                {
                    new DialogueItem(" ", "섬 안쪽으로 들어가자, 나무로 지어진 펜션들이 보인다."),
                    new DialogueItem("사라", "이쪽으로 오세요 선장님."),
                    new DialogueItem(" ", "사라는 팬션의 문을 열어 방 안을 보여 준다."),
                    new DialogueItem("사라", "필요한 건 대부분 준비해 뒀어요."),
                    new DialogueItem("사라", "늘 드시던 영양제도 챙겨놨어요. 자기 전에 드세요!"),
                    new DialogueItem("{PLAYER}", "'영양제까지 챙겨주다니.. 역시 사라는 정말 친절해.'"),
                    new DialogueItem("{PLAYER}", " 응. 고마워, 사라."),
                    new DialogueItem("사라", "별말씀을요."),
                    new DialogueItem("사라", "저는 이만 가볼게요."),
                    new DialogueItem("사라", "영양제 꼭 드시고 주무셔야해요!"),
                    new DialogueItem("{PLAYER}", " 그래 알겠어.",null, true),
                    new DialogueItem("사라", "그럼 안녕히 주무세요, 선장님."),
                    new DialogueItem("{PLAYER}", "'... 정말 신기하네.'"),
                    new DialogueItem("{PLAYER}", "'동화 속 인물이랑, 이렇게 자연스럽게 대화를 나누고 있다니....'")
                };


            //DAY2
            case "Chapter2_Intro":
                return new List<DialogueItem>
                {
                    new DialogueItem("", "아침 햇살이 창문으로 들어온다."),
                    new DialogueItem("", "잠시 후, 문을 두드리는 소리와 함께 사라가 들어온다."),
                    new DialogueItem("사라", "좋은 아침이에요, 잠은 잘 주무셨나요?"),
                    new DialogueItem("사라", "오늘 날씨가 참 좋아요!"),
                    new DialogueItem("{PLAYER}", "어.. 응"),
                    new DialogueItem("{PLAYER}", "'왜 난 여전히 동화 속에 있는거지?'"),
                    new DialogueItem("사라", "저, 오늘 아침에도 산책하러 갈건데,"),
                    new DialogueItem("사라", "선장님도 저랑 같이 가실래요?"),
                    new DialogueItem("{PLAYER}", "음..", Resources.Load<ChoiceSetData>("ChoiceData/Sara-Choice-3")),
                };

            case "Route_A2": //…… 어디로 가는데?
                return new List<DialogueItem>
                {
                    new DialogueItem("사라", "네? 그것도 기억 못 하세요?"),
                    new DialogueItem("사라", "당연히 항상 산책하는 해변이죠!"),
                    new DialogueItem(" ", "사라는 조금 어이없다는 듯 {PLAYER}를 바라본다."),
                    new DialogueItem("사라", "정말, 선장님도 참. 장난치지 말고 얼른 준비하고 나오세요!")
                };

            case "Route_B2"://그래, 같이가자.
                return new List<DialogueItem>
                {
                    new DialogueItem("사라", "좋아요! 그럼 빨리 준비하고 나오세요."),
                    new DialogueItem("사라", "밖에서 기다리고 있을게요!"),
                    new DialogueItem(" ", "사라는 가벼운 발걸음으로 방을 나선다.")
                };

            case "Route_C2"://너무 좋지! 같이 가자.
                return new List<DialogueItem>
                {
                    new DialogueItem("사라", "하하, 선장님과 오랜만에 같이 해변을 산책할 생각을 하니까 벌써 설레네요."),
                    new DialogueItem("사라", "그럼 얼른 준비하고 나오세요!"),
                    new DialogueItem("사라", "기다리고 있을게요!"),
                    new DialogueItem("{PLAYER}","'사라가 이렇게 설레하는 모습을 보니, 나도 덩달아 설레는 기분이 드네.'")
                };

            case "Chapter2_Event1":
                return new List<DialogueItem>
                {
                   new DialogueItem("", "잔잔한 파도 소리가 들린다. 햇빛이 수면 위에서 반짝이고, 부드러운 바람이 불어온다."),
                   new DialogueItem("사라", "오늘은 바람이 참 좋네요. 이렇게 걷고 있으니까 기분도 좋아지는 것 같아요."),
                   new DialogueItem("{PLAYER}", "응. 정말 좋네."),
                   new DialogueItem("사라", "그죠? 오랜만에 선장님과 걸으니까 더 좋은거 같아요."),
                   new DialogueItem("{PLAYER}", "사라는 여기가 왜 좋아?"),
                   new DialogueItem("사라", "흠.. 저 바다 너머를 보고 있으면 마음이 편안해지거든요."),
                   new DialogueItem("사라", "또 파도 소리를 듣고 있으면 복잡했던 생각도 조금씩 사라지는 것 같아요."),
                   new DialogueItem("사라", "그래서인지 이곳에 오면 생각도 정리되고 의지가 강해지는 것 같아요."),
                   new DialogueItem("{PLAYER}", "의지? 어떤 의지?"),
                   new DialogueItem("사라", "하하, 아녜요."),
                   new DialogueItem("사라", "선장님은 어때요?"),
                   new DialogueItem("{PLAYER}", "어?", Resources.Load<ChoiceSetData>("ChoiceData/Sara-Choice-4")),
                   
                };

            case "Route_A2-1": // 뭐,, 괜찮네.
                return new List<DialogueItem>
                {
                    new DialogueItem("사라", "원래 선장님도 좋아하시지 않으셨나요?")
   
                };

            case "Route_B2-1"://확실히 경치는 좋네. 왜 좋아하는지 알겠어.
                return new List<DialogueItem>
                {
                    new DialogueItem("사라", "그렇죠? 특히 파도 소리를 듣고 있으면 문득 옛날 생각이 나곤 해요.")
                };

            case "Route_C2-1"://사라가 여기서 편하게 쉴 수 있다니 다행이네.
                return new List<DialogueItem>
                {
                    new DialogueItem("사라", "...그렇게 말해 주시니 기쁘네요."),
                    new DialogueItem("{PLAYER}", "'왠지 마냥 좋아하는거 같진 않네..'"),
                    new DialogueItem("사라", "다음에도 같이 산책하러 와요, {PLAYER} 선장님!")
                };

            case "Chapter2_Event2":
                return new List<DialogueItem>
               {
                    new DialogueItem("", "두 사람은 해변을 따라 천천히 걷는다. 사라는 수평선 너머를 바라본다."),
                    new DialogueItem("{PLAYER}", "사라는 바다를 정말 좋아하는구나."),
                    new DialogueItem("사라", "바다라기보단.. 저 너머에 있는 수평선이 참 신기한 거 같아요."),
                    new DialogueItem("사라", " 저렇게 끝없이 펼쳐져 있는 끝에 무엇이 있을 지 궁금하달까요."),
                    new DialogueItem("{PLAYER}", "수평선이라,,,..."),
                    new DialogueItem("사라", "저 너머에는 어떤 풍경이 있을까요? 어떤 곳이 있고, 어떤 사람들이 살고 있을까요?"),
                    new DialogueItem("{PLAYER}", "사라는 섬 밖을 나가 보고 싶어?"),
                    new DialogueItem("사라", "글쎄요…… 아직 저는 여기서 바라보는 것만으로도 충분한 거 같아요."),
                    new DialogueItem("{PLAYER}", "그래도 언젠가는 직접 가 볼 수 있을 거야."),
                    new DialogueItem("", "사라는 잠시 {PLAYER}를 바라본다. 이내 눈을 살짝 휘며 웃는다."),
                    new DialogueItem("사라", "{PLAYER} 선장님은 참 다정하시네요."),
                    new DialogueItem("", "사라는 다시 바다 쪽으로 시선을 돌린다."),
                    new DialogueItem("사라", "오늘은 바람도 좋고, 파도 소리도 참 좋네요. 조금 더 있다가 돌아갈까요?"),
                    new DialogueItem("{PLAYER}", "그래. 조금만 더 있다 가자."),
                    new DialogueItem("{PLAYER}", "'바다는 끝없이 펼쳐져 있는데, 사라는 이곳에서 바라보는 것만으로도 충분하다고 했지.'"),
                    new DialogueItem("{PLAYER}", "'……언젠가는 사라도 바다 너머를 직접 볼 수 있으면 좋겠네.'"),
                    new DialogueItem("", "두 사람은 나란히 서서 한동안 바다를 바라본다.")
               };

            case "Day2_End":
                return new List<DialogueItem>
               {
                new DialogueItem("", "{PLAYER}는 침대 옆에 놓인 영양제를 바라본다."),
                new DialogueItem("{PLAYER}", "'오늘 나쁘지 않은 하루였어.'"),
                new DialogueItem("{PLAYER}", "'사라와 함께 바다를 걷고 이야기를 나누고…… 이런 일상도 괜찮네.'"),
                new DialogueItem("{PLAYER}", "'그러고 보니 사라가 오늘도 꼭 챙겨 먹으라고 했었지.'", null, true),
                new DialogueItem("", "어디선가 사라의 목소리가 들리는듯 하다.."),
                new DialogueItem("사라", "'안녕히 주무세요, 선장님.'")
               };


            //DAY3
            case "Chapter3_Intro":
                return new List<DialogueItem>
                {
                    new DialogueItem("{PLAYER}", "으음……."),
                    new DialogueItem("", "몸을 일으키려 하지만 평소보다 몸이 무겁다."),
                    new DialogueItem("{PLAYER}","'잠은 충분히 잔 것 같은데, 머릿속이 조금 흐릿하다'"),
                    new DialogueItem("{PLAYER}", "……뭐지. 왜 이렇게 몸이 무겁지?"),
                    new DialogueItem("", "창밖의 풍경은 어제와 다를 것 없이 평화롭다."),
                    new DialogueItem("", "그때 문을 두드리는 소리가 들린다."),
                    new DialogueItem("사라", "선장님, 일어나셨어요?"),
                    new DialogueItem("{PLAYER}", "응,"),
                    new DialogueItem("사라", "좋은 아침이에요, 선장님!"),
                    new DialogueItem("{PLAYER}", "좋은 아침."),
                    new DialogueItem("", "사라는 인사를 건네다가 내 얼굴을 한참 응시한다."),
                    new DialogueItem("사라", "……선장님, 혹시 어젯밤에 잠을 설쳤나요?"),
                    new DialogueItem("{PLAYER}", "응? 왜?"),
                    new DialogueItem("사라", "오늘은 조금 피곤해 보이셔서요. 어디 불편하신 곳은 없으세요?"),
                    new DialogueItem("{PLAYER}", "글쎄. 그냥 몸이 조금 무거운 것 같기도 하고."),
                    new DialogueItem("", "사라는 잠시 나를 살피더니 조심스럽게 입을 연다."),
                    new DialogueItem("사라", "그러고 보니…… 어제 드린 영양제는 잘 챙겨 드셨죠?"),
                    new DialogueItem("", "사라는 나를 바라보며 다시 한번 말을 건넨다."),
                    new DialogueItem("사라", "선장님의 건강을 위해서라도 영양제는 꼭 챙겨 드셔야 해요.",Resources.Load<ChoiceSetData>("ChoiceData/Sara-Choice-5"))

                };

            case "Route_A3"://알았어, 그렇게까지 잔소리할 필요는 없잖아.
                return new List<DialogueItem>
                {
                    new DialogueItem("사라", "...제가 너무 참견했나요?"),
                    new DialogueItem("사라", "그래도 선장님이 건강하셨으면 하는 건 진심이에요.")
                };

            case "Route_B3"://알았어. 기억해 둘게.
                return new List<DialogueItem>
                {
                    new DialogueItem("사라", "하하, 절대 잊지마세요!")
                };

            case "Route_C3"://당연하지, 사라가 챙겨 주는 거니까 잊지 않을게.
                return new List<DialogueItem>
                {
                    new DialogueItem("사라", "앞으로도 꼭 챙겨 드세요!")
                };

            case "Chapter3_Next":
                return new List<DialogueItem>
                {
                     new DialogueItem("사라", "그럼 저는 할 일이 있어서 이만 가볼게요. 이따 또 뵈어요, 선장님."),
                     new DialogueItem("", "사라가 방을 나간다."),
                     new DialogueItem("{PLAYER}","'...이상하네..'"),
                     new DialogueItem("{PLAYER}","'이렇게 누군가가 매일 아침 찾아와 주는 것도, 어딘가 익숙하면서 낯선 느낌이야.'"),
                     new DialogueItem("{PLAYER}","'하긴. 여기는 원래……'"),
                     new DialogueItem("{PLAYER}","'……아니, 됐다. 일단 밖을 나가서 뭐라도 하자.'")

                };

            case "Chapter3_Event1":
                return new List<DialogueItem>
                {
                    new DialogueItem("", "섬 중앙 광장에는 아침 햇살이 가득 들어와 있다. 광장 구석에선 사라가 꽃잎들을 엮고 있다."),
                    new DialogueItem("사라", "선장님! 내려오셨나봐요!"),
                    new DialogueItem("{PLAYER}", "응 조금 둘러볼까 하고. 사라는 뭐하고 있어?"),
                    new DialogueItem("사라", "섬을 꾸밀 소품을 좀 제작하고 있었어요."),
                    new DialogueItem("사라", "오늘도 좋은 하루 보내요, 선장님."),
                    new DialogueItem("{PLAYER}", "그래. 사라도."),
                    new DialogueItem("", "{PLAYER}는 광장을 둘러본다."),
                    new DialogueItem("", "익숙한 풍경 너머로 들려오는 파도 소리. 모든 것이 평범하고 평화롭다."),
                    new DialogueItem("{PLAYER}", "'신기하네.'"),
                    new DialogueItem("{PLAYER}", "'내가 읽었던 동화 속에 직접 들어와 있다니.'"),
                    new DialogueItem("{PLAYER}", "'처음에는 그저 신기하기만 했는데....'"),
                    new DialogueItem("{PLAYER}", "'며칠 지내다 보니 진짜로 여기서 생활하고 있다는 게 실감 나기 시작했어.'"),
                    new DialogueItem("사라", "선장님? 무슨 생각을 그렇게 하세요?"),
                    new DialogueItem("{PLAYER}", "아, 그냥. 여기 풍경이 참 좋다고 생각했어."),
                    new DialogueItem("사라", "하하, 그렇죠? 저도 이 섬이 정말 좋아요."),
                    new DialogueItem("사라", "이런 곳에서 지낼 수 있다니, 참 행복한 일이죠?"),
                    new DialogueItem("{PLAYER}", "응. 그런 것 같아."),
                    new DialogueItem("", "사라는 풍경을 바라보다가 문득 웃으며 말한다."),
                    new DialogueItem("사라", "하하, 저도 이런 풍경을 보고 있으면 마치 동화 속에 있는 것 같은 착각이 들어요."),
                    new DialogueItem("{PLAYER}", "그러게. 나는 실제로 동화 속 세계에 들어와 있는 거지만."),
                    new DialogueItem("", "말을 내뱉고 나서야 {PLAYER}는 자신이 무심코 한 말을 깨닫는다."),
                    new DialogueItem("사라", "……네?"),
                    new DialogueItem("{PLAYER}", "아, 그냥 혼잣말이야."),
                    new DialogueItem("사라", "...선장님은 가끔 재미있는 말씀을 하시네요. 무슨 꿈이라도 꾸신 거예요?"),
                    new DialogueItem("{PLAYER}", "'아차. 무심코 말해 버렸네.'"),
                    new DialogueItem("{PLAYER}", "'……그래도 이상할 건 없겠지. 원래 읽었던 이야기 속에 들어와 있다는 건 사실이니까.'"),
                    new DialogueItem("{PLAYER}", "사라는 이곳이 동화 속 세계라는 생각 안 해 봤어?"),
                    new DialogueItem("사라", "흠.. 선장님은 상상력이 풍부하시네요. 저에겐 그냥 평범한 섬이라고 생각하는걸요?"),
                    new DialogueItem("사라", "...왜요? 뭔가 이상한가요?", Resources.Load<ChoiceSetData>("ChoiceData/Sara-Choice-6"))
                };


            case "Route_A3-1"://음.. 뭔가 이상하다는 생각 안들어?
                return new List<DialogueItem>
                {
                    new DialogueItem("사라", "...영양제는 잘 챙겨드시죠?"),
                    new DialogueItem("사라", "아니면.. 잠을 잘 못 주무셨나요?"),
                    new DialogueItem("{PLAYER}", "아, 아니야 그냥 헛소리 한거야."),
                };

            case "Route_B3-1"://아냐, 이상하다는 생각은 안 들어. 그냥 신기할 뿐이야.
                return new List<DialogueItem>
                {
                    new DialogueItem("사라", "하하, 선장님도 참..."),
                    new DialogueItem("사라", "가끔은 너무 깊게 생각하지 않으셔도 괜찮아요.")
                };

            case "Route_C3-1"://뭐, 그렇다 해도 사라랑 함께 있으면 즐거우니까.
                return new List<DialogueItem>
                {
                    new DialogueItem("사라", " ……정말요?"),
                    new DialogueItem("", "사라가 환하게 웃는다."),
                    new DialogueItem("사라", " 저도 선장님과 함께 있는 시간이 좋아요..."),
                };


            case "Chapter3_Next1":
                return new List<DialogueItem>
                {
                     new DialogueItem("{PLAYER}", "'사실 이상한 점이야 많지...'"),
                     new DialogueItem("{PLAYER}", "'나한테는 분명 동화 속 세계인데, 이곳에서 살아가는 사라에게는 그냥 일상인 걸까?'"),
                     new DialogueItem("", "{PLAYER}는 잠시 사라의 얼굴을 바라본다. 사라는 여전히 평소와 다름없는 표정이다."),
                     new DialogueItem("", "사라는 다시 나를 바라본다."),
                     new DialogueItem("사라", "오늘도 평온한 하루 되시길 바라요, 선장님."),
                     new DialogueItem("{PLAYER}", "그래. 사라도."),
                     new DialogueItem("{PLAYER}", "'……동화 속 세계.'"),
                     new DialogueItem("{PLAYER}", "'정말 신기한 일이야.'"),
                     new DialogueItem("{PLAYER}", "'책 속에서 읽었던 이야기의 등장인물과 직접 이야기를 나누고, 같은 공간에서 하루를 보내고 있다니.'"),
                     new DialogueItem("{PLAYER}", "'이런 평화로운 나날들이 지속된다면… 행복한 결말로 다가가는 건가.'"),
                     new DialogueItem("", "창문 너머의 바다가 햇빛을 받아 반짝인다."),
                };

            case "Chapter3_End":
                return new List<DialogueItem>
                {
                    new DialogueItem("", "밤이 찾아온다. {PLAYER}는 침대 옆에 놓인 영양제를 바라본다."),
                    new DialogueItem("{PLAYER}", "오늘은 조금 피곤한 하루였어."),
                    new DialogueItem("{PLAYER}", "...내일은 좀 더 개운하게 일어날 수 있으면 좋겠다.", null, true),
                    new DialogueItem("", "또 어디선가 사라의 목소리가 들리는듯 하다.."),
                    new DialogueItem("사라", "'안녕히 주무세요, 선장님.'")

                };

            default:
                return new List<DialogueItem>
                {
                    new DialogueItem("시스템", "등록되지 않은 대사 키입니다.")
                };


        }
    }
    public static string GetNextScriptKey(string currentKey)
    {
        switch (currentKey)
        {
            case "Chapter1_Intro":
                return "Chapter1_Event";

            // ===== DAY 1 =====
            case "Route_A1":
            case "Route_B1":
            case "Route_C1":
                return "Chapter1_Next";

            case "Route_A1-1":
            case "Route_B1-1":
            case "Route_C1-1":
                return "Chapter1_End";


            // ===== DAY 2 =====
            case "Route_A2":
            case "Route_B2":
            case "Route_C2":
                return "Chapter2_Event1";

            case "Route_A2-1":
            case "Route_B2-1":
            case "Route_C2-1":
                return "Chapter2_Event2";

            case "Chapter2_Event2":
                return "Day2_End";


            // ===== DAY 3 =====
            case "Route_A3":
            case "Route_B3":
            case "Route_C3":
                return "Chapter3_Next";

            case "Chapter3_Next":
                return "Chapter3_Event1";

            case "Route_A3-1":
            case "Route_B3-1":
            case "Route_C3-1":
                return "Chapter3_Next1";

            case "Chapter3_Next1":
                return "Chapter3_End";


            default:
                return null; // 다음으로 이어질 키가 없으면 대화 종료
        }
    }
}