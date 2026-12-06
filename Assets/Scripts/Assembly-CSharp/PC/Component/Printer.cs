using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace PC.Component
{
	[RequireComponent(typeof(AudioSource))]
	public class Printer : Device
	{
		[SerializeField]
		private TextureLoader paperPrefab;

		[SerializeField]
		private GameObject paperInput;

		[SerializeField]
		private GameObject indicator;
		[SerializeField]
		public ColorYmck totalInk = new ColorYmck(1, 1, 1, 1);
		[SerializeField]
		public ColorYmck remainingInk = new ColorYmck(1, 1, 1, 1);

		[SerializeField]
		private int remainingPaper;

		[SerializeField]
		private Transform pivot;

		[SerializeField]
		private float[] printStepIntervals;

		[SerializeField]
		private Vector3 endPoint;

		[SerializeField]
		private AudioClip refillSound;

		private AudioSource source;

		private Color[] sourceColors;

		private int width;

		private int height;

		private bool grayscale;

		private int copies;

		private int RemainingPaper
		{
			get
			{
				return remainingPaper;
			}
			set
            {
				remainingPaper = value;
				if (paperInput != null)
                {
					paperInput.SetActive(value > 0);
                }
            }
		}

		public bool Busy { get; private set; }

		protected override void Awake()
		{
			base.Awake();
			source = GetComponent<AudioSource>();
		}

		public void PrintPicture(Texture2D picture, bool grayscale, int copies)
		{
			if (Busy) return;

			Busy = true;
			if (indicator != null) indicator.SetActive(true);
			if (picture == null) return;

			sourceColors = picture.GetPixels();
			width = picture.width;
			height = picture.height;
			this.grayscale = grayscale;
			this.copies = copies;

			if (source != null)
			{
				source.time = 0f;
				source.Play();
			}

			StartCoroutine(PrintingAnimation());
		}

		private IEnumerator PrintingAnimation()
		{
			if (printStepIntervals == null || printStepIntervals.Length == 0) yield break;

			yield return new WaitForSeconds(printStepIntervals[0]);

			while (copies > 0 && remainingPaper > 0)
			{
				var colors = sourceColors != null ? new Color[sourceColors.Length] : null;

				copies--;
				RemainingPaper = remainingPaper - 1;

				if (source != null)
				{
					source.time = printStepIntervals[0];
					source.Play();
				}

				if (pivot != null) pivot.localPosition = Vector3.zero;

				byte[] png;
				var tex = PrintAvailableArea(sourceColors, colors, width, height, out png);

				var obj = Instantiate(paperPrefab, pivot.position, pivot.rotation);
				obj.SetTexture(tex, png);

				var tr = obj.transform;
				var rb = tr != null ? tr.GetComponent<Rigidbody>() : null;

				if (rb != null)
				{
					rb.isKinematic = true;
					rb.detectCollisions = false;
				}

				if (tr != null && pivot != null) tr.SetParent(pivot);

				int len = printStepIntervals.Length;
				for (int i = 1; i <= len; i++)
				{
					float current = i == len
						? (source != null && source.clip != null ? source.clip.length : printStepIntervals[len - 1])
						: printStepIntervals[i];
					float previous = printStepIntervals[i - 1];
					float interval = current - previous;

					float value = (float)i / len;
					float t = 0f;
					var last = pivot != null ? pivot.localPosition : Vector3.zero;

					while (t < 1f)
					{
						t += Time.deltaTime / interval;

						float te = t * 5f;
						if (te > 1f) te = 1f;
						if (te < 0f) te = 0f;

						float v = value;
						if (v > 1f) v = 1f;
						if (v < 0f) v = 0f;

						var target = Vector3.Lerp(Vector3.zero, endPoint, v);
						if (pivot != null) pivot.localPosition = Vector3.Lerp(last, target, te);

						yield return null;
					}
				}

				if (tr != null) tr.SetParent(null);
				if (rb != null)
				{
					rb.isKinematic = false;
					rb.detectCollisions = true;
				}
			}

			if (source != null) source.Stop();
			Busy = false;
			if (indicator != null) indicator.SetActive(false);

			var ach = CloudOnceManager.Instance.GetAchievementFromId("print_master");
			if (ach != null) ach.Increment(1f, null);
		}

		private Texture2D PrintAvailableArea(Color[] sourceColors, Color[] buffer, int width, int height, out byte[] pngData)
		{
			pngData = null;
			if (buffer == null || sourceColors == null) return null;

			var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
			tex.filterMode = FilterMode.Point;

			float usedY = 0f;
			float usedM = 0f;
			float usedC = 0f;
			float usedK = 0f;

			int count = buffer.Length;
			for (int i = 0; i < count; i++)
			{
				var src = sourceColors[i];

				if (!grayscale)
				{
					var cmyk = ColorYmck.FromRgb(src.r, src.g, src.b);

					usedY += cmyk.y;
					usedM += cmyk.m;
					usedC += cmyk.c;
					usedK += cmyk.k;

					float yUse = Mathf.Min(cmyk.y, remainingInk.y);
					float mUse = Mathf.Min(cmyk.m, remainingInk.m);
					float cUse = Mathf.Min(cmyk.c, remainingInk.c);
					float kUse = Mathf.Min(cmyk.k, remainingInk.k);

					var outRgb = new ColorYmck(yUse, mUse, cUse, kUse).ToRgb();
					buffer[i] = new Color(outRgb.r, outRgb.g, outRgb.b, outRgb.a);
				}
				else
				{
					float lum = src.r * 0.299f + src.g * 0.587f + src.b * 0.114f;

					usedK += 1f - lum;

					if (remainingInk.k <= 0f)
						buffer[i] = new Color(1f, 1f, 1f, 1f);
					else
						buffer[i] = new Color(lum, lum, lum, 1f);
				}
			}

			float inv = 1f / count;
			float inkMultiplier = 5f;

			if (!grayscale)
			{
				remainingInk.y = Mathf.Max(0f, remainingInk.y - usedY * inv * inkMultiplier);
				remainingInk.m = Mathf.Max(0f, remainingInk.m - usedM * inv * inkMultiplier);
				remainingInk.c = Mathf.Max(0f, remainingInk.c - usedC * inv * inkMultiplier);
				remainingInk.k = Mathf.Max(0f, remainingInk.k - usedK * inv * inkMultiplier);
			}
			else
			{
				remainingInk.k = Mathf.Max(0f, remainingInk.k - usedK * inv * inkMultiplier);
			}

			tex.SetPixels(buffer);
			pngData = ImageConversion.EncodeToPNG(tex);
			tex.Apply(false, true);
			return tex;
		}

		private void OnCollisionEnter(Collision collision)
		{
			if (collision == null) return;
			var col = collision.collider;
			if (col == null) return;

			if (col.CompareTag("Ink"))
			{
				var ink = col.GetComponent<PrinterInk>();
				if (ink != null)
				{
					if (ink.y) remainingInk.y = totalInk.y;
					if (ink.m) remainingInk.m = totalInk.m;
					if (ink.c) remainingInk.c = totalInk.c;
					if (ink.k) remainingInk.k = totalInk.k;
					if (source != null) source.PlayOneShot(refillSound);
					Destroy(col.gameObject);
				}
				return;
			}

			if (col.CompareTag("Paper"))
			{
				var loader = col.GetComponent<TextureLoader>();
				if (loader != null && loader.IsEmpty())
				{
					RemainingPaper = remainingPaper + 1;
					Destroy(collision.gameObject);
				}
			}
		}

		private void CalculateInkUsage(Texture2D texture)
		{
			if (texture == null) return;
			var pixels = texture.GetPixels();
			if (pixels == null || pixels.Length == 0) return;

			float r = 0f, g = 0f, b = 0f;
			int n = pixels.Length;
			for (int i = 0; i < n; i++)
			{
				var c = pixels[i];
				r += c.r;
				g += c.g;
				b += c.b;
			}

			r /= n;
			g /= n;
			b /= n;

			ColorYmck.FromRgb(r, g, b);
		}

		public override void ToData(JObject jObject)
		{
			base.ToData(jObject);
			jObject["y"] = remainingInk.y;
			jObject["m"] = remainingInk.m;
			jObject["c"] = remainingInk.c;
			jObject["k"] = remainingInk.k;
			jObject["paper"] = remainingPaper;
		}

		public override void FromData(JObject jObject)
		{
			base.FromData(jObject);
			if (jObject == null) return;

			var yTok = jObject["y"];
			var mTok = jObject["m"];
			var cTok = jObject["c"];
			var kTok = jObject["k"];
			var pTok = jObject["paper"];

			if (yTok != null) remainingInk.y = yTok.Value<float>();
			if (mTok != null) remainingInk.m = mTok.Value<float>();
			if (cTok != null) remainingInk.c = cTok.Value<float>();
			if (kTok != null) remainingInk.k = kTok.Value<float>();
			if (pTok != null) RemainingPaper = pTok.Value<int>();
		}
	}
}
