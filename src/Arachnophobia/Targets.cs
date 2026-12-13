namespace Arachnophobia;

sealed record Target(string Name, string AoPath, string[] Segments);

static class Targets
{
	static readonly string[] MeleeSpider = ["LegsShape", "GlowLegsShape", "AntennasShape", "FrontTeethShape", "DroolShape"];
	static readonly string[] BlackStrider = ["leg_opaqueShape", "leg_transparentShape", "hairShape", "fang_bigShape", "fang_smallShape"];
	static readonly string[] SpiderSabre = ["Leg_low1Shape", "Leg_low2Shape", "Leg_low3Shape", "Leg_Blade_low1Shape", "Fangs_lowShape", "Fangs_1_lowShape", "Fangs_big_lowShape",
		"hair_leg_01Shape", "hair_leg_02Shape", "hair_leg_03Shape", "hair_leg_04Shape", "hair_low_abdomenShape", "hair_mouthShape"];
	static readonly string[] BabySpider = ["legs_FShape", "legs_BShape", "legs_M_Shape1", "legs_M_Shape2", "teethShape"];
	static readonly string[] BabySpiderTumour = ["legs_FShape", "legs_BShape", "legs_M_1Shape", "legs_M_2Shape", "teethShape"];
	static readonly string[] ResizedTumourSpider = ["legsShape", "leg_lumpsShape", "body_lumps_and_teethShape"];
	static readonly string[] TumourSpider = ["TSM_L_Leg_01Shape", "TSM_L_Leg_02Shape", "TSM_L_Leg_03Shape", "TSM_L_Leg_04Shape",
		"TSM_R_Leg_01Shape", "TSM_R_Leg_02Shape", "TSM_R_Leg_03Shape", "TSM_R_Leg_04Shape"];
	static readonly string[] IceHermitSpider = ["IHS_BodyShape", "IHS_TeethShape"];
	static readonly string[] CyclopsSpider = ["L_leg_Shape1", "L_leg_2_upperShape", "L_leg_2_lowerShape", "L_leg_3_upperShape", "L_leg_3_lowerShape", "L_leg_4_upperShape", "L_leg_4_lowerShape",
		"R_leg_2_upperShape", "R_leg_2_lowerShape", "R_leg_3_upperShape", "R_leg_3_lowerShape", "R_leg_4_upperShape", "R_leg_4_lowerShape",
		"L_mandible_Shape1", "L_mandible_Shape2", "L_mandible_Shape3", "R_mandible_Shape1", "R_mandible_Shape2", "R_mandible_Shape3"];

	public static readonly Target[] All =
	[
		new("Vault Lurker", "Metadata/Monsters/DemonSpiders/MeleeSpider/MeleeSpider.ao", MeleeSpider),
		new("Soot Weaver", "Metadata/Monsters/DemonSpiders/MeleeSpider/MeleeSpiderRed.ao", MeleeSpider),
		new("Black Strider", "Metadata/Monsters/DemonSpiders/BlackStrider/BlackStrider.ao", BlackStrider),
		new("Black Strider (Runemarked)", "Metadata/Monsters/DemonSpiders/BlackStrider/Runemarked/BlackStriderRunemarked.ao", BlackStrider),
		new("Cinder Spider", "Metadata/Monsters/DemonSpiders/SpiderSabre/SpiderSabre.ao", SpiderSabre),
		new("Slab-clotted Crawler", "Metadata/Monsters/TumourMonsters/Spiders/BabyStatueSpider.ao", BabySpider),
		new("Bloated Crawler", "Metadata/Monsters/TumourMonsters/Spiders/BeastBabyStatueSpider.ao", BabySpider),
		new("Viscid Crawler", "Metadata/Monsters/TumourMonsters/Spiders/BabyTumourSpider.ao", BabySpiderTumour),
		new("Bloated Crawler (Tumour)", "Metadata/Monsters/TumourMonsters/Spiders/BeastBabyTumourSpider.ao", BabySpiderTumour),
		new("Writhing Terror", "Metadata/Monsters/TumourMonsters/Spiders/BabyTumourSpiderRare.ao", ResizedTumourSpider),
		new("Congealed Crawler", "Metadata/Monsters/TumourMonsters/Spiders/TumourSpiderBlack.ao", TumourSpider),
		new("Boneflesh Crawler", "Metadata/Monsters/TumourMonsters/Spiders/BeastTumourSpider.ao", TumourSpider),
		new("Krell Throatgnasher", "Metadata/Monsters/LeagueExpeditionNew/Expedition2/ArachnidFaction/TumourSpider/ExpeditionTumourSpider.ao", TumourSpider),
		new("Skullbearer", "Metadata/Monsters/IceHermitSpider/IceHermitSpider.ao", IceHermitSpider),
		new("Krell Skullcrawler", "Metadata/Monsters/LeagueExpeditionNew/Expedition2/ArachnidFaction/HermitSpider/ExpeditionHermitSpider.ao", IceHermitSpider),
		new("Cask Crawler", "Metadata/Monsters/BarrelHermitSpider/BarrelHermitSpider.ao", ["HermitSpiderShape"]),
		new("Fettered Spider", "Metadata/Monsters/Sanctified/Spider/SanctifiedSpider.ao", ["SanctifiedBabySpiderShape"]),
		new("The Aberration", "Metadata/Monsters/CyclopsSpiderBoss/CyclopsSpiderBoss.ao", CyclopsSpider),
		new("Wicked Amalgam", "Metadata/Monsters/CyclopsSpiderBoss/CyclopsSpiderBeast.ao", [.. CyclopsSpider, "R_leg_Shape1"]),
	];
}
