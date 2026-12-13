// ============================================================================
// p1 — Matriks IQ için hacim profili (Volume Profile) + POC indikatörü
// Copyright (c) 2026 deneme-yanilma
// SPDX-License-Identifier: MIT  (lisans metni: deponun LICENSE dosyası)
// Kod «olduğu gibi» sağlanır; yatırım tavsiyesi değildir.
// Kurulum, parametreler ve işleyiş: p1_elkitabi.docx
// ============================================================================

using System;
using System.Collections.Generic;
using System.Linq;
using System.ComponentModel;
using System.Globalization;
using Matriks.Data.Identifiers;
using Matriks.Data.Symbol;
using Matriks.Engines;
using Matriks.Indicators;
using Matriks.Symbols;
using Matriks.AlgoTrader;
using Matriks.Trader.Core;
using Matriks.Trader.Core.Fields;
using Matriks.Trader.Core.TraderModels;
using Matriks.Lean.Algotrader.AlgoBase;
using Matriks.Lean.Algotrader.Models;
using Matriks.Lean.Algotrader.Trading;
using Matriks.Enumeration;

namespace Matriks.Lean.Algotrader
{

	[IndicatorInformationAttribute("p1", IndicatorDrawingArea.OnDataSeries)]
	[IndicatorLineInformationAttribute(new[]
		{ "poc_p1", "e2_p1", "e3_p1", "e4_p1", "e5_p1", "e6_p1",
		  "e7_p1", "e8_p1", "e9_p1", "e10_p1", "e11_p1", "e12_p1",
		  "e13_p1", "e14_p1", "e15_p1", "e16_p1", "e17_p1", "e18_p1",
		  "e19_p1", "e20_p1", "e21_p1", "e22_p1", "e23_p1", "e24_p1",
		  "e25_p1", "e26_p1", "e27_p1", "e28_p1", "e29_p1", "e30_p1" })]
	public class p1 : MatriksIndicator
	{

		[DefaultValue(true)]
		public bool Goster { get; set; }
		[DefaultValue(true)]
		public bool Lookback { get; set; }
		[DefaultValue("")]
		public string BasTar { get; set; }
		[DefaultValue("00:00")]
		public string BasSaat { get; set; }
		[DefaultValue("")]
		public string BitTar { get; set; }
		[DefaultValue("23:59")]
		public string BitSaat { get; set; }
		[DefaultValue(250)]
		public int BarSayisi { get; set; }
		[DefaultValue(24)]
		public int SatirSayisi { get; set; }
		[DefaultValue(0)]
		public decimal PriceStep { get; set; }
		[DefaultValue(15)]
		public int MaxUzunluk { get; set; }
		[DefaultValue(20)]
		public int SagBosluk { get; set; }
		[DefaultValue(60)]
		public int SaydamlikYuzde { get; set; }
		[DefaultValue(0)]
		public int CizimTipi { get; set; }
		[DefaultValue(14)]
		public int HistogramKalinlik { get; set; }
		[DefaultValue(true)]
		public bool PocGoster { get; set; }
		[DefaultValue(true)]
		public bool PocTekCizgi { get; set; }
		[DefaultValue(true)]
		public bool SurekliPoc { get; set; }
		[DefaultValue("white")]
		public string PocRenk { get; set; }
		[DefaultValue(2)]
		public int PocKalinlik { get; set; }
		[DefaultValue(true)]
		public bool PocDegerGoster { get; set; }
		[DefaultValue(true)]
		public bool HistogramGoster { get; set; }
		[DefaultValue(true)]
		public bool BilgiEtiketi { get; set; }
		[DefaultValue(true)]
		public bool OranGoster { get; set; }
		[DefaultValue(typeof(decimal), "0.5")]
		public decimal OranKaydir { get; set; }
		[DefaultValue(20)]
		public int UzunlukOran { get; set; }
		[DefaultValue(0)]
		public int DolguKat { get; set; }
		[DefaultValue(1)]
		public int AdGoster { get; set; }
		[DefaultValue(typeof(decimal), "0")]
		public decimal EtiketKaydir { get; set; }

		private const int MAKS_KOVA = 120;
		private const int ALT_MAKS = 8;
		private const string ADI = "p1";
		private const int ORAN_CIZGI = 30;
		private List<int> _oranL = new List<int>();
		private List<int> _oranX = new List<int>();
		private List<decimal> _oranV = new List<decimal>();
		private const int POC_MAKS = 150;
		private const int LTF_BAR_LIMIT = 5000;
		private int _kimlik = 0;
		private DateTime _baslangic = DateTime.MinValue;
		private DateTime _bitis = DateTime.MinValue;
		private bool _bitisVarMi = false;
		private SymbolPeriod[] _adaylar;
		private SymbolPeriod _ltf = SymbolPeriod.Min60;
		private decimal[] _rowAlis;
		private decimal[] _rowSatis;
		private decimal _pmin, _pmax, _ha, _step;
		private int _numRows;
		private string _sonImza = "";
		private int _prevInfoBar = -1;
		private decimal _prevInfoV = 0m;
		private int _prevPocBar = -1;
		private decimal _prevPocV = 0m;
		private bool _adimUyari = false;
		private bool _tarihHata = false;
		public override void OnInit()
		{
			_kimlik = new Random(Guid.NewGuid().GetHashCode()).Next(1000, 9999);
			DateTime t;
			_tarihHata = false;

			string basFull = (BasTar ?? "").Trim();
			if (basFull.Length > 0)
			{
				string sa = (BasSaat ?? "").Trim();
				if (sa.Length > 0) basFull = basFull + " " + sa;
				if (TryParseDate(basFull, false, out t)) _baslangic = t;
				else _tarihHata = true;
			}
			string bitFull = (BitTar ?? "").Trim();
			if (bitFull.Length > 0)
			{
				string sa = (BitSaat ?? "").Trim();
				if (sa.Length > 0) bitFull = bitFull + " " + sa;
				if (TryParseDate(bitFull, true, out t)) { _bitis = t; _bitisVarMi = true; }
				else _tarihHata = true;
			}
			if (SatirSayisi < 1) SatirSayisi = 24;
			_adaylar = new SymbolPeriod[]
			{
				SymbolPeriod.Min, SymbolPeriod.Min5, SymbolPeriod.Min15, SymbolPeriod.Min30,
				SymbolPeriod.Min60, SymbolPeriod.Min240, SymbolPeriod.Day
			};
			for (int a = 0; a < _adaylar.Length; a++)
			{
				try { AddSymbol(Symbol, _adaylar[a]); } catch { }
			}
		}
		public override void OnStopped() { try { TumSil(); OranSil(); } catch { } }
		public override void Dispose(bool disposing) { try { TumSil(); OranSil(); } catch { } base.Dispose(disposing); }

		private dynamic SecLtfVeri(DateTime basTarih, DateTime bitTarih, out string etiket, out bool notReady)
		{
			etiket = ""; notReady = false;
			bool anyData = false;
			for (int a = 0; a < _adaylar.Length; a++)
			{
				SymbolPeriod tf = _adaylar[a];
				dynamic b = null;
				try { b = GetBarData(Symbol, tf); } catch { b = null; }
				if (b == null || b.Close == null || b.Close.Count == 0) continue;
				anyData = true;
				int m = b.Close.Count;
				bool covers = false;
				try { covers = (b.Time[0] <= basTarih); } catch { covers = false; }
				if (!covers) continue;
				int cnt = 0;
				for (int j = m - 1; j >= 0; j--)
				{
					DateTime tj; try { tj = b.Time[j]; } catch { continue; }
					if (tj > bitTarih) continue;
					if (tj < basTarih) break;
					cnt++;
					if (cnt >= LTF_BAR_LIMIT) break;
				}
				if (cnt <= 0) continue;
				if (cnt >= LTF_BAR_LIMIT) continue;
				etiket = tf.ToString();
				_ltf = tf;
				return b;
			}
			notReady = !anyData;
			return null;
		}

		private decimal AdimBul(decimal fiyat)
		{
			if (PriceStep > 0m) return PriceStep;
			string s = "";
			try { s = Symbol.ToString().ToUpperInvariant(); } catch { }
			if (!s.StartsWith("F_")) return SpotAdim(fiyat);
			string kok = "";
			for (int i = 2; i < s.Length; i++) { char c = s[i]; if (c >= '0' && c <= '9') break; kok += c; }
			if (kok.StartsWith("XU")) return 1.00m;
			if (kok == "USDTRY" || kok == "EURTRY") return 0.001m;
			if (kok == "EURUSD" || kok == "GBPUSD") return 0.0001m;
			if (kok == "RUBTRY") return 0.00001m;
			if (kok == "CNHTRY") return 0.0001m;
			if (kok == "XAUUSD") return 0.10m;
			if (kok.StartsWith("XAUTRY")) return 0.10m;
			if (kok == "XAGUSD") return 0.010m;
			if (kok == "XPTUSD" || kok == "XPDUSD") return 0.10m;
			try { decimal tk = GetPriceStepForBistViop(Symbol, fiyat); if (tk > 0) return tk; } catch { }
			_adimUyari = true;
			return PayVadeliAdim(fiyat);
		}
		private decimal SpotAdim(decimal f)
		{
			if (f < 20m) return 0.01m; else if (f < 50m) return 0.02m; else if (f < 100m) return 0.05m;
			else if (f < 250m) return 0.10m; else if (f < 500m) return 0.25m; else if (f < 1000m) return 0.50m;
			else if (f < 2500m) return 1.00m; else return 2.50m;
		}
		private decimal PayVadeliAdim(decimal f)
		{
			if (f < 100m) return 0.01m; else if (f < 500m) return 0.05m; else if (f < 1000m) return 0.10m;
			else if (f < 2500m) return 0.25m; else return 0.50m;
		}

		private decimal HesaplaTvHacimAraligi(decimal pmin, decimal pmax, int N, decimal tick)
		{
			decimal aralik = pmax - pmin;
			if (aralik <= 0 || tick <= 0 || N < 1) return tick;
			long totalTicks = (long)Math.Round(aralik / tick, MidpointRounding.AwayFromZero);
			if (totalTicks < 1) return tick;
			double rawTpr = (double)totalTicks / N;
			long tprDown = (long)Math.Floor(rawTpr);
			long tprUp = (long)Math.Ceiling(rawTpr);
			if (tprDown < 1) tprDown = 1;
			if (tprUp < 1) tprUp = 1;
			long rowsDown = (long)Math.Ceiling((double)totalTicks / tprDown);
			long rowsUp = (long)Math.Ceiling((double)totalTicks / tprUp);
			long farkDown = Math.Abs(rowsDown - N);
			long farkUp = Math.Abs(rowsUp - N);
			long ticksPerRow = (farkDown <= farkUp) ? tprDown : tprUp;
			if (ticksPerRow < 1) ticksPerRow = 1;
			return ticksPerRow * tick;
		}

		private void BinleAlisSatis(decimal open, decimal close, decimal high, decimal low, decimal volume, decimal oncekiKapanis)
		{
			if (volume <= 0 || _step <= 0) return;
			bool alisMi;
			if (close > open) alisMi = true;
			else if (close < open) alisMi = false;
			else if (oncekiKapanis > 0m && close > oncekiKapanis) alisMi = true;
			else if (oncekiKapanis > 0m && close < oncekiKapanis) alisMi = false;
			else alisMi = true;
			decimal range = high - low;
			if (range <= 0)
			{

				if (alisMi) EkleSatir(close, volume, 0m);
				else EkleSatir(close, 0m, volume);
				return;
			}
			if (alisMi) BinDagit(low, high, volume, 0m);
			else BinDagit(low, high, 0m, volume);
		}
		private void BinDagit(decimal altFiyat, decimal ustFiyat, decimal alisToplam, decimal satisToplam)
		{
			if (altFiyat >= ustFiyat || _step <= 0) return;
			int binSayisi = (int)Math.Round((ustFiyat - altFiyat) / _step);
			if (binSayisi < 1) binSayisi = 1;
			decimal alisPerBin = alisToplam / binSayisi;
			decimal satisPerBin = satisToplam / binSayisi;
			for (int i = 0; i < binSayisi; i++)
				EkleSatir(altFiyat + i * _step, alisPerBin, satisPerBin);
		}
		private void EkleSatir(decimal fiyat, decimal alis, decimal satis)
		{
			if (_ha <= 0 || _numRows <= 0) return;
			int r = (int)Math.Floor((double)((fiyat - _pmin) / _ha));
			if (r < 0) r = 0; if (r >= _numRows) r = _numRows - 1;
			_rowAlis[r] += alis;
			_rowSatis[r] += satis;
		}
		private decimal SatirFiyat(int r)
		{
			decimal ham = _pmin + (r + 0.5m) * _ha;
			return Math.Round(ham / _step, MidpointRounding.AwayFromZero) * _step;
		}
		private int PocSatirBul()
		{
			int pr = -1; decimal mx = 0m;
			for (int r = 0; r < _numRows; r++)
			{
				decimal t = _rowAlis[r] + _rowSatis[r];
				if (t > mx) { mx = t; pr = r; }
			}
			return pr;
		}

		private System.Windows.Media.Color Renk(byte r, byte g, byte b)
		{
			int sy = SaydamlikYuzde; if (sy < 0) sy = 0; if (sy > 95) sy = 95;
			byte a = (byte)(255 * (100 - sy) / 100);
			return System.Windows.Media.Color.FromArgb(a, r, g, b);
		}

		private System.Windows.Media.Color RenkKoyu(byte r, byte g, byte b)
		{
			return System.Windows.Media.Color.FromArgb(255, r, g, b);
		}

		private System.Windows.Media.Color PocRengiCoz()
		{
			string c = (PocRenk ?? "").Trim().ToLowerInvariant();
			if (c == "yellow" || c == "sari" || c == "sarı") return System.Windows.Media.Colors.Yellow;
			if (c == "cyan" || c == "camgobegi") return System.Windows.Media.Colors.Cyan;
			if (c == "orange" || c == "turuncu") return System.Windows.Media.Colors.Orange;
			if (c == "red" || c == "kirmizi" || c == "kırmızı") return System.Windows.Media.Colors.Red;
			if (c == "green" || c == "yesil" || c == "yeşil") return System.Windows.Media.Colors.Green;
			if (c == "blue" || c == "mavi") return System.Windows.Media.Colors.Blue;
			if (c == "gray" || c == "grey" || c == "gri") return System.Windows.Media.Colors.Gray;
			return System.Windows.Media.Colors.White;
		}

		private string PocRenkAd()
		{
			string c = (PocRenk ?? "").Trim().ToLowerInvariant();
			if (c == "yellow" || c == "sari" || c == "sarı") return "yellow";
			if (c == "cyan" || c == "camgobegi") return "cyan";
			if (c == "orange" || c == "turuncu") return "orange";
			if (c == "red" || c == "kirmizi" || c == "kırmızı") return "red";
			if (c == "green" || c == "yesil" || c == "yeşil") return "green";
			if (c == "blue" || c == "mavi") return "blue";
			if (c == "gray" || c == "grey" || c == "gri") return "gray";
			return "white";
		}
		private string SegAdi(int r, string p, int s) { return "p1_" + _kimlik + "_b" + r + "_" + p + "_" + s; }
		private string PocAdi(int i) { return "p1_" + _kimlik + "_poc_" + i; }

		private void OranSil()
		{
			for (int i = 0; i < _oranX.Count; i++)
			{ try { SetPointTitle(_oranL[i], _oranX[i], "", IconLocation.OnPoint, _oranV[i], false, "white"); } catch { } }
			_oranL.Clear(); _oranX.Clear(); _oranV.Clear();
		}

		private int AlisYuzde(int r)
		{
			decimal t = _rowAlis[r] + _rowSatis[r];
			if (t <= 0m) return 0;
			int a = (int)Math.Round(100m * _rowAlis[r] / t, MidpointRounding.AwayFromZero);
			if (a < 0) a = 0; if (a > 100) a = 100;
			return a;
		}
		private void TumSil()
		{
			for (int r = 0; r < MAKS_KOVA; r++)
				for (int s = 0; s < ALT_MAKS; s++)
				{
					try { DeleteHorizantal(SegAdi(r, "g", s)); } catch { }
					try { DeleteHorizantal(SegAdi(r, "k", s)); } catch { }
				}
			for (int i = 0; i < POC_MAKS; i++) { try { DeleteHorizantal(PocAdi(i)); } catch { } }
		}
		private void CizParca(int r, string p, decimal seviyeAlt, int x1, int x2, System.Windows.Media.Color renk)
		{
			int xa = Math.Min(x1, x2), xb = Math.Max(x1, x2);
			if (xa == xb) return;

			int kat = DolguKat > ALT_MAKS ? ALT_MAKS : DolguKat;
			if (CizimTipi != 2 && kat >= 2)
			{
				for (int i = 0; i < kat; i++)
				{
					decimal sevI = seviyeAlt + ((decimal)i + 0.5m) / kat * _ha;
					try { DrawHorizantal(sevI, 2, renk, StrokeDashArrayEnum.Line, (decimal)xa, (decimal)xb, SegAdi(r, p, i)); } catch { }
				}
				return;
			}
			int kal = (CizimTipi == 2) ? 2 : HistogramKalinlik;
			decimal sev = seviyeAlt + 0.5m * _ha;
			try { DrawHorizantal(sev, kal, renk, StrokeDashArrayEnum.Line, (decimal)xa, (decimal)xb, SegAdi(r, p, 0)); } catch { }
		}

		private void ProfilVeCiz(dynamic bd, dynamic altBd, int wBas, int wSon, int currentBar,
								 DateTime basTarih, DateTime bitTarih, bool lookbackMod,
								 string kaynakIn, bool ltfKapsar)
		{
			var oO = new List<decimal>(); var oH = new List<decimal>(); var oL = new List<decimal>();
			var oC = new List<decimal>(); var oV = new List<decimal>(); var oT = new List<DateTime>();
			string kaynak;
			if (ltfKapsar && altBd != null)
			{
				kaynak = kaynakIn;
				int m = altBd.Close.Count;
				for (int j = 0; j < m; j++)
				{
					DateTime tj; try { tj = altBd.Time[j]; } catch { continue; }
					if (tj < basTarih) continue;
					if (tj > bitTarih) break;
					oO.Add(altBd.Open[j]); oH.Add(altBd.High[j]); oL.Add(altBd.Low[j]);
					oC.Add(altBd.Close[j]); oV.Add(altBd.Volume[j]); oT.Add(tj);
				}
			}
			else
			{
				kaynak = "Chart";
				for (int i = wBas; i <= wSon; i++)
				{
					DateTime ti; try { ti = bd.Time[i]; } catch { ti = DateTime.MinValue; }
					oO.Add(bd.Open[i]); oH.Add(bd.High[i]); oL.Add(bd.Low[i]);
					oC.Add(bd.Close[i]);
					decimal vv = 0m; try { vv = bd.Volume[i]; } catch { }
					oV.Add(vv); oT.Add(ti);
				}
			}
			int cnt = oT.Count;
			if (cnt == 0) return;
			_pmin = decimal.MaxValue; _pmax = decimal.MinValue;
			for (int j = 0; j < cnt; j++)
			{
				if (oL[j] < _pmin) _pmin = oL[j];
				if (oH[j] > _pmax) _pmax = oH[j];
			}
			if (_pmax <= _pmin) return;

			decimal guncel = 0m;
			_adimUyari = false;
			try { guncel = bd.Close[bd.Close.Count - 1]; } catch { guncel = 0m; }
			if (guncel <= 0m) { guncel = (_pmin + _pmax) / 2m; _adimUyari = true; }
			_step = AdimBul(guncel);
			if (_step <= 0) return;
			_ha = HesaplaTvHacimAraligi(_pmin, _pmax, SatirSayisi, _step);
			if (_ha <= 0) return;
			_numRows = (int)Math.Round((double)((_pmax - _pmin) / _ha)) + 1;
			if (_numRows < 1) _numRows = 1;
			if (_numRows > MAKS_KOVA) _numRows = MAKS_KOVA;
			_rowAlis = new decimal[_numRows];
			_rowSatis = new decimal[_numRows];
			int len = wSon - wBas + 1;
			decimal[] pocF = new decimal[len];
			for (int i = 0; i < len; i++) pocF[i] = 0m;
			int cb = wBas;
			decimal oncekiPoc = 0m;
			for (int j = 0; j < cnt; j++)
			{
				DateTime tj = oT[j];
				while (cb < wSon)
				{
					DateTime tcbNext; try { tcbNext = bd.Time[cb + 1]; } catch { tcbNext = DateTime.MaxValue; }
					if (tj >= tcbNext)
					{
						int pr0 = PocSatirBul();
						decimal pf0 = (pr0 >= 0) ? SatirFiyat(pr0) : oncekiPoc;
						if (pf0 <= 0m) { try { pf0 = bd.Close[cb]; } catch { pf0 = oncekiPoc; } }
						pocF[cb - wBas] = pf0; oncekiPoc = pf0; cb++;
					}
					else break;
				}
				if (oV[j] > 0m) BinleAlisSatis(oO[j], oC[j], oH[j], oL[j], oV[j], j > 0 ? oC[j - 1] : 0m);
			}
			int prF = PocSatirBul();
			decimal finalPoc = (prF >= 0) ? SatirFiyat(prF) : oncekiPoc;
			if (finalPoc <= 0m) { try { finalPoc = bd.Close[wSon]; } catch { } }
			while (cb <= wSon) { pocF[cb - wBas] = finalPoc; cb++; }
			decimal maxTotal = 0m; int dolu = 0;
			for (int r = 0; r < _numRows; r++)
			{
				decimal t = _rowAlis[r] + _rowSatis[r];
				if (t > maxTotal) maxTotal = t;
				if (t > 0m) dolu++;
			}
			if (maxTotal <= 0m) return;

			if (PocGoster && !PocTekCizgi && SurekliPoc)
			{
				for (int b = wBas; b <= wSon; b++)
				{
					decimal pv = pocF[b - wBas];
					if (pv <= 0m) { try { pv = bd.Close[b]; } catch { } }
					try { SetLine(0, b, pv); } catch { }
				}
			}

			int pk = PocKalinlik < 1 ? 1 : PocKalinlik;
			decimal toplamAlis = 0m;
			for (int r = 0; r < _numRows; r++) toplamAlis += _rowAlis[r];
			string imza = Goster + "|" + Lookback + "|" + CizimTipi + "|" + PocGoster + "|" + PocTekCizgi + "|"
						+ PocRenk + "|" + BilgiEtiketi + "|" + HistogramGoster + "|" + SurekliPoc + "|"
						+ PocDegerGoster + "|" + pk + "|" + HistogramKalinlik + "|" + SaydamlikYuzde + "|"
						+ MaxUzunluk + "|" + _numRows + "|" + prF + "|" + wBas + "|" + wSon + "|"
						+ kaynak + "|" + cnt + "|" + _step + "|" + Math.Round(maxTotal, 2) + "|"
						+ Math.Round(toplamAlis, 2) + "|" + OranGoster + "|" + OranKaydir + "|"
						+ UzunlukOran + "|" + DolguKat + "|" + AdGoster + "|" + EtiketKaydir + "|" + _adimUyari + "|" + _tarihHata;
			if (imza == _sonImza) return;
			_sonImza = imza;
			TumSil();
			OranSil();

			if (HistogramGoster)
			{
				int maxLen = (MaxUzunluk) < 2 ? 2 : MaxUzunluk;
				if (!lookbackMod && UzunlukOran > 0)
				{
					int pencereBar = wSon - wBas + 1;
					int oranLen = (int)Math.Round(pencereBar * UzunlukOran / 100.0);
					if (oranLen < 2) oranLen = 2;
					maxLen = oranLen;
				}
				int taban = lookbackMod ? (currentBar + Math.Max(0, SagBosluk)) : wBas;
				var yesil = Renk(0, 200, 0);
				var kirmizi = Renk(220, 40, 40);
				bool deltaMod = (CizimTipi == 1);
				bool deltaToplam = (CizimTipi == 3);
				var yesilKoyu = RenkKoyu(0, 200, 0);
				var kirmiziKoyu = RenkKoyu(220, 40, 40);

				bool oranBas = OranGoster && !lookbackMod;
				int oranSira = 0;
				for (int r = 0; r < _numRows; r++)
				{
					decimal total = _rowAlis[r] + _rowSatis[r];
					if (total <= 0m) continue;
					int totalLen = (int)Math.Round((double)(total / maxTotal) * maxLen);
					if (totalLen < 1) totalLen = 1;
					decimal seviyeAlt = _pmin + r * _ha;
					int aPct = AlisYuzde(r);
					bool alisBaskin = _rowAlis[r] >= _rowSatis[r];
					if (deltaToplam)
					{

						decimal fark = Math.Abs(_rowAlis[r] - _rowSatis[r]);
						int koyuLen = (int)Math.Round((double)(totalLen * (fark / total)));
						if (koyuLen < 0) koyuLen = 0; if (koyuLen > totalLen) koyuLen = totalLen;
						int solukLen = totalLen - koyuLen;
						var koyu = alisBaskin ? yesilKoyu : kirmiziKoyu;
						var soluk = alisBaskin ? yesil : kirmizi;
						if (lookbackMod)
						{
							if (koyuLen > 0) CizParca(r, "g", seviyeAlt, taban - koyuLen, taban, koyu);
							if (solukLen > 0) CizParca(r, "k", seviyeAlt, taban - totalLen, taban - koyuLen, soluk);
						}
						else
						{
							if (koyuLen > 0) CizParca(r, "g", seviyeAlt, taban, taban + koyuLen, koyu);
							if (solukLen > 0) CizParca(r, "k", seviyeAlt, taban + koyuLen, taban + totalLen, soluk);
						}
					}
					else if (deltaMod)
					{

						var renk = alisBaskin ? yesil : kirmizi;
						string p = alisBaskin ? "g" : "k";
						if (lookbackMod) CizParca(r, p, seviyeAlt, taban - totalLen, taban, renk);
						else CizParca(r, p, seviyeAlt, taban, taban + totalLen, renk);
					}
					else
					{
						int buyLen = (int)Math.Round((double)(totalLen * (_rowAlis[r] / total)));
						if (buyLen < 0) buyLen = 0; if (buyLen > totalLen) buyLen = totalLen;
						int sellLen = totalLen - buyLen;
						if (lookbackMod)
						{
							if (buyLen > 0) CizParca(r, "g", seviyeAlt, taban - buyLen, taban, yesil);
							if (sellLen > 0) CizParca(r, "k", seviyeAlt, taban - buyLen - sellLen, taban - buyLen, kirmizi);
						}
						else
						{
							if (buyLen > 0) CizParca(r, "g", seviyeAlt, taban, taban + buyLen, yesil);
							if (sellLen > 0) CizParca(r, "k", seviyeAlt, taban + buyLen, taban + buyLen + sellLen, kirmizi);
						}
					}

					if (oranBas)
					{
						string yazi = (deltaMod || deltaToplam)
							? ("%" + (alisBaskin ? aPct : 100 - aPct))
							: ("%" + aPct + " %" + (100 - aPct));
						int cizgi = oranSira % ORAN_CIZGI;
						int x = wBas - 1 - (oranSira / ORAN_CIZGI);
						oranSira++;
						if (x < 0) continue;
						decimal v = seviyeAlt + 0.5m * _ha + OranKaydir * _ha;
						try { SetPointTitle(cizgi, x, yazi + " ", IconLocation.OnPoint, v, false, "white"); } catch { }
						_oranL.Add(cizgi); _oranX.Add(x); _oranV.Add(v);
					}
				}
			}

			if (PocGoster)
			{
				var pocRenk = PocRengiCoz();
				if (PocTekCizgi)
				{
					int sonX = (wSon > wBas) ? wSon : wBas + 1;
					try { DrawHorizantal(finalPoc, pk, pocRenk, StrokeDashArrayEnum.Line, (decimal)wBas, (decimal)sonX, PocAdi(0)); } catch { }
				}
				else if (!SurekliPoc)
				{
					int segNo = 0;
					int segStart = wBas; decimal segVal = pocF[0];
					for (int i = wBas + 1; i <= wSon && segNo < POC_MAKS - 1; i++)
					{
						decimal v = pocF[i - wBas];
						if (v != segVal)
						{
							try { DrawHorizantal(segVal, pk, pocRenk, StrokeDashArrayEnum.Line, (decimal)segStart, (decimal)i, PocAdi(segNo)); } catch { }
							segNo++; segStart = i; segVal = v;
						}
					}
					int sonX = (wSon > segStart) ? wSon : segStart + 1;
					try { DrawHorizantal(segVal, pk, pocRenk, StrokeDashArrayEnum.Line, (decimal)segStart, (decimal)sonX, PocAdi(segNo)); } catch { }
				}

				bool adBas = AdGoster == 1;
				if (PocDegerGoster || adBas)
				{
					string pocYazi = PocDegerGoster ? ("POC " + finalPoc.ToString("0.##")) : "";
					if (adBas) pocYazi = (pocYazi.Length > 0) ? (ADI + " " + pocYazi) : ADI;
					decimal pocV = finalPoc + EtiketKaydir * _ha;
					if (_prevPocBar >= 0 && (_prevPocBar != currentBar || _prevPocV != pocV))
					{ try { SetPointTitle(0, _prevPocBar, "", IconLocation.OnPoint, _prevPocV, false, "white"); } catch { } }
					try { SetPointTitle(0, currentBar, pocYazi, IconLocation.OnPoint, pocV, false, PocRenkAd()); } catch { }
					_prevPocBar = currentBar; _prevPocV = pocV;
				}
				else if (_prevPocBar >= 0)
				{
					try { SetPointTitle(0, _prevPocBar, "", IconLocation.OnPoint, _prevPocV, false, "white"); } catch { }
					_prevPocBar = -1;
				}
			}

			if (BilgiEtiketi)
			{
				string basT; try { basT = bd.Time[wBas].ToString("dd/MM/yyyy"); } catch { basT = "?"; }
				string bitT = lookbackMod ? "simdi" : (_bitisVarMi ? _bitis.ToString("dd/MM/yyyy") : "simdi");
				string yazi = dolu + "/" + _numRows + " satir | " + kaynak + " " + cnt + "bar | " + basT + " -> " + bitT;
				if (_adimUyari) yazi += " | ADIM?";
				if (_tarihHata) yazi += " | TARIH?";
				decimal bilgiV = _pmin + (_numRows + 1) * _ha + EtiketKaydir * _ha;
				if (_prevInfoBar >= 0 && (_prevInfoBar != wBas || _prevInfoV != bilgiV))
				{ try { SetPointTitle(0, _prevInfoBar, "", IconLocation.OnPoint, _prevInfoV, false, "white"); } catch { } }
				try { SetPointTitle(0, wBas, yazi, IconLocation.OnPoint, bilgiV, false, "white"); } catch { }
				_prevInfoBar = wBas; _prevInfoV = bilgiV;
			}
		}

		public override void OnDataUpdate(int currentBar, decimal inputValue, DateTime barDateTime)
		{
			var bd = Instrument.SymbolBarData;
			if (bd == null || bd.Close == null) return;
			int n = bd.Close.Count;
			if (n <= 2 || currentBar < 0 || currentBar >= n) return;
			SetLine(0, currentBar, bd.Close[currentBar]);

			for (int c = 1; c < ORAN_CIZGI; c++) { try { SetLine(c, currentBar, bd.Close[currentBar]); } catch { } }

			if (!Goster)
			{
				if (currentBar == n - 1)
				{
					TumSil();
					OranSil();
					if (_prevPocBar >= 0) { try { SetPointTitle(0, _prevPocBar, "", IconLocation.OnPoint, _prevPocV, false, "white"); } catch { } _prevPocBar = -1; }
					if (_prevInfoBar >= 0) { try { SetPointTitle(0, _prevInfoBar, "", IconLocation.OnPoint, _prevInfoV, false, "white"); } catch { } _prevInfoBar = -1; }
					_sonImza = "OFF";
				}
				return;
			}
			bool dateMode = (!Lookback) && (_baslangic > DateTime.MinValue);
			int wBas, wSon;
			if (dateMode)
			{
				if (barDateTime < _baslangic) return;
				if (_bitisVarMi && barDateTime > _bitis) return;
				wBas = 0;
				for (int i = 0; i < n; i++)
				{
					DateTime ti; try { ti = bd.Time[i]; } catch { continue; }
					if (ti >= _baslangic) { wBas = i; break; }
				}
				wSon = currentBar;
			}
			else
			{
				int lb = BarSayisi < 5 ? 5 : BarSayisi;
				wBas = Math.Max(0, (n - 1) - lb);
				if (currentBar < wBas) return;
				wSon = currentBar;
			}
			if (wSon < wBas) return;
			bool pencereSonu;
			if (!dateMode) pencereSonu = (currentBar == n - 1);
			else
			{
				bool sonrakiBitisAsiyor = false;
				if (_bitisVarMi && currentBar + 1 < n)
				{ try { sonrakiBitisAsiyor = bd.Time[currentBar + 1] > _bitis; } catch { } }
				pencereSonu = (currentBar == n - 1) || sonrakiBitisAsiyor;
			}
			if (!pencereSonu) return;
			DateTime basTarih, bitTarih;
			try { basTarih = dateMode ? _baslangic : bd.Time[wBas]; } catch { basTarih = DateTime.MinValue; }

			bitTarih = (dateMode && _bitisVarMi) ? _bitis : DateTime.MaxValue;
			string ltfEtiket; bool notReady;
			dynamic altBd = SecLtfVeri(basTarih, bitTarih, out ltfEtiket, out notReady);
			if (altBd == null && notReady) return;
			bool ltfKapsar = (altBd != null);
			ProfilVeCiz(bd, altBd, wBas, wSon, currentBar, basTarih, bitTarih, !dateMode, ltfEtiket, ltfKapsar);
		}

		private bool TryParseDate(string s, bool bitisMi, out DateTime result)
		{
			result = DateTime.MinValue;
			if (string.IsNullOrWhiteSpace(s)) return false;
			s = s.Trim().Replace('.', '/');
			string[] fmts = { "dd/MM/yyyy HH:mm", "dd/MM/yyyy HH:mm:ss", "dd/MM/yyyy H:mm", "dd/MM/yyyy H:mm:ss", "dd/MM/yyyy" };
			foreach (var f in fmts)
			{
				DateTime t;
				if (DateTime.TryParseExact(s, f, CultureInfo.InvariantCulture, DateTimeStyles.None, out t))
				{
					if (f == "dd/MM/yyyy" && bitisMi) t = t.AddHours(23).AddMinutes(59);
					result = t; return true;
				}
			}
			return false;
		}
	}

}
