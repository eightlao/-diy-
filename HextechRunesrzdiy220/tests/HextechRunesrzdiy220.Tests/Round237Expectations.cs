namespace HextechRunesrzdiy220.Tests;

/// <summary>round237 的 11 语文案基线：火堆诅咒开启时敌我诅咒项链的短描述（火堆以外不可见）。</summary>
internal static class Round237Expectations
{
	internal static readonly string[] Languages = ["ara", "eng", "esp", "fra", "jpn", "kor", "ptb", "rus", "spa", "tha", "zhs"];

	/// <summary>我方诅咒项链（117）火堆诅咒版：在回合开始时获得能量，你无法看清火堆以外的房间类型。</summary>
	internal static readonly IReadOnlyDictionary<string, string> Relic117FireCurse = new Dictionary<string, string>(StringComparer.Ordinal)
	{
		["ara"] = "اكسب طاقة في بداية كل دور. لا يمكنك رؤية أنواع الغرف غير مواقع الراحة.",
		["eng"] = "Gain Energy at the start of each turn. You cannot see room types other than Rest Sites.",
		["esp"] = "Obtienes Energía al inicio de cada turno. No puedes ver los tipos de sala que no sean los puntos de descanso.",
		["fra"] = "Gagnez de l'Énergie au début de chaque tour. Vous ne pouvez pas voir les types de salle autres que les Sites de repos.",
		["jpn"] = "ターン開始時、エナジーを得る。休憩所以外の部屋の種類を見ることができない。",
		["kor"] = "턴 시작 시 에너지를 얻습니다. 휴식 장소 이외의 방 종류는 볼 수 없습니다.",
		["ptb"] = "Ganhe Energia no início de cada turno. Você não pode ver tipos de sala além de Locais de Descanso.",
		["rus"] = "В начале хода получите энергию. Вы не можете видеть типы комнат, кроме лагерей.",
		["spa"] = "Ganas Energía al comienzo de cada turno. No puedes ver los tipos de sala que no sean los Lugares de descanso.",
		["tha"] = "ตอนเริ่มต้นเทิร์น ได้รับพลังงาน คุณไม่สามารถเห็นประเภทของห้องอื่นนอกจากจุดพัก",
		["zhs"] = "在回合开始时获得能量，你无法看清火堆以外的房间类型"
	};

	/// <summary>敌方诅咒项链（169）火堆诅咒版：你无法看清火堆以外的房间类型。</summary>
	internal static readonly IReadOnlyDictionary<string, string> Enemy169FireCurse = new Dictionary<string, string>(StringComparer.Ordinal)
	{
		["ara"] = "لا يمكنك رؤية أنواع الغرف غير مواقع الراحة.",
		["eng"] = "You cannot see room types other than Rest Sites.",
		["esp"] = "No puedes ver los tipos de sala que no sean los puntos de descanso.",
		["fra"] = "Vous ne pouvez pas voir les types de salle autres que les Sites de repos.",
		["jpn"] = "休憩所以外の部屋の種類を見ることができない。",
		["kor"] = "휴식 장소 이외의 방 종류는 볼 수 없습니다.",
		["ptb"] = "Você não pode ver tipos de sala além de Locais de Descanso.",
		["rus"] = "Вы не можете видеть типы комнат, кроме лагерей.",
		["spa"] = "No puedes ver los tipos de sala que no sean los Lugares de descanso.",
		["tha"] = "คุณไม่สามารถเห็นประเภทของห้องอื่นนอกจากจุดพัก",
		["zhs"] = "你无法看清火堆以外的房间类型"
	};
}
