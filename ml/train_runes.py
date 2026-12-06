"""Train the six-class Runebound CNN on real Quick, Draw! numpy bitmaps.

Each class uses the first 5,000 bitmap rows, without synthetic augmentation.
The seed controls a stratified 80/10/10 split and training shuffle. HTTPS range
reads avoid downloading unused rows. Original source row indices and hashes
are recorded; every run gets a new artifact directory.
"""
from __future__ import annotations

import argparse
import copy
import datetime as dt
import hashlib
import io
import json
import os
from pathlib import Path
import random
import time
import urllib.request

import numpy as np
import torch
from torch import nn
from torch.utils.data import DataLoader, TensorDataset

ROOT = Path(__file__).resolve().parents[1]
CLASSES = ["circle", "lightning", "star", "sword", "crown", "dragon"]
LEVELS = [2, 1, 3, 3, 4, 5]
SOURCE = "https://storage.googleapis.com/quickdraw_dataset/full/numpy_bitmap/{}.npy"
LICENSE_URL = "https://creativecommons.org/licenses/by/4.0/"


def emit(**values):
    print(json.dumps(values, ensure_ascii=False), flush=True)


def save_json(path: Path, value):
    path.write_text(json.dumps(value, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")


def fetch_prefix(url: str, count: int) -> bytes:
    request = urllib.request.Request(url, headers={"Range": f"bytes=0-{count-1}"})
    with urllib.request.urlopen(request, timeout=60) as response:
        data = response.read(count)
    if len(data) != count:
        raise RuntimeError(f"Incomplete dataset response: expected {count}, got {len(data)}")
    return data


def load_class(name: str, count: int):
    destination = ROOT / "ml/data/raw" / f"{name}.first{count}.npy"
    destination.parent.mkdir(parents=True, exist_ok=True)
    url = SOURCE.format(name)
    if destination.exists():
        images = np.load(destination, allow_pickle=False)
        origin = "existing project-local subset"
    else:
        header = io.BytesIO(fetch_prefix(url, 1024))
        version = np.lib.format.read_magic(header)
        if version == (1, 0):
            shape, fortran, dtype = np.lib.format.read_array_header_1_0(header)
        elif version == (2, 0):
            shape, fortran, dtype = np.lib.format.read_array_header_2_0(header)
        else:
            raise RuntimeError(f"Unsupported numpy source header: {version}")
        if fortran or dtype != np.dtype("uint8") or len(shape) != 2 or shape[1] != 784 or shape[0] < count:
            raise RuntimeError(f"Unexpected bitmap layout for {name}: {shape}, {dtype}, fortran={fortran}")
        offset = header.tell()
        content = fetch_prefix(url, offset + count * 784)
        images = np.frombuffer(content, dtype=np.uint8, count=count*784, offset=offset).reshape(count, 784).copy()
        np.save(destination, images, allow_pickle=False)
        origin = "HTTPS prefix range from the official numpy bitmap file"
    if images.shape != (count, 784) or images.dtype != np.uint8:
        raise RuntimeError(f"Unexpected cached subset shape/dtype for {name}")
    record = {
        "class": name, "source_url": url, "source_rows": [0, count-1],
        "sample_count": count, "sampling": "first N rows; no claim of random sampling from full source",
        "subset_sha256": hashlib.sha256(destination.read_bytes()).hexdigest(),
        "local_path": destination.relative_to(ROOT).as_posix(), "retrieval": origin,
    }
    emit(dataset=name, rows=count, subset_sha256=record["subset_sha256"])
    return images, record


class RuneCnn(nn.Module):
    def __init__(self):
        super().__init__()
        self.layers = nn.Sequential(
            nn.Conv2d(1, 16, 3, padding=1), nn.ReLU(), nn.MaxPool2d(2),
            nn.Conv2d(16, 32, 3, padding=1), nn.ReLU(), nn.MaxPool2d(2),
            nn.Flatten(), nn.Linear(32*7*7, 64), nn.ReLU(), nn.Dropout(0.15), nn.Linear(64, 6),
        )

    def forward(self, images):
        return self.layers(images)


@torch.inference_mode()
def evaluate(model, loader):
    model.eval()
    correct = total = 0
    confusion = torch.zeros((6, 6), dtype=torch.int64)
    for images, labels in loader:
        predictions = model(images).argmax(1)
        correct += int((predictions == labels).sum())
        total += len(labels)
        confusion += torch.bincount(labels*6 + predictions, minlength=36).reshape(6, 6)
    return correct / total, confusion.numpy()


def export_and_validate(model, example_images, run_dir):
    import onnx
    import onnxruntime as ort
    model.eval()
    output = run_dir / "runes.onnx"
    torch.onnx.export(
        model, torch.zeros(1, 1, 28, 28), str(output), dynamo=False,
        input_names=["input"], output_names=["logits"], opset_version=15,
    )
    exported = onnx.load(str(output))
    onnx.checker.check_model(exported)
    options = ort.SessionOptions()
    options.intra_op_num_threads = 2
    options.inter_op_num_threads = 1
    session = ort.InferenceSession(str(output), sess_options=options, providers=["CPUExecutionProvider"])
    max_error = 0.0
    agreements = 0
    with torch.inference_mode():
        for image in example_images:
            tensor = image.unsqueeze(0)
            expected = model(tensor).numpy()
            actual = session.run(["logits"], {"input": tensor.numpy()})[0]
            max_error = max(max_error, float(np.max(np.abs(expected-actual))))
            agreements += int(expected.argmax(1)[0] == actual.argmax(1)[0])
    if max_error > 0.0001 or agreements != len(example_images):
        raise RuntimeError(f"ONNX parity failed: max_abs_error={max_error}, agreements={agreements}")
    return {"onnx_checker": "PASS", "samples": len(example_images), "label_agreements": agreements,
            "max_abs_logit_error": max_error, "opset": 15,
            "input_shape": [1,1,28,28], "output": "six raw logits; apply softmax in Unity",
            "sha256": hashlib.sha256(output.read_bytes()).hexdigest()}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--per-class", type=int, default=5000)
    parser.add_argument("--seed", type=int, default=42)
    parser.add_argument("--epochs", type=int, default=12)
    parser.add_argument("--batch-size", type=int, default=128)
    parser.add_argument("--threads", type=int, default=4)
    options = parser.parse_args()
    if options.per_class != 5000 or options.seed != 42:
        raise ValueError("The approved experiment requires exactly 5000 images/class and seed 42")
    random.seed(options.seed)
    np.random.seed(options.seed)
    torch.manual_seed(options.seed)
    torch.set_num_threads(options.threads)
    torch.use_deterministic_algorithms(True)
    os.environ.setdefault("MPLCONFIGDIR", str(ROOT / ".cache/matplotlib"))
    run_id = dt.datetime.now(dt.timezone.utc).strftime("train-%Y%m%dT%H%M%S%fZ")
    run_dir = ROOT / "ml/artifacts" / run_id
    run_dir.mkdir(parents=True, exist_ok=False)
    emit(run_directory=run_dir.relative_to(ROOT).as_posix(), device="cpu", threads=options.threads)
    started = time.monotonic()
    try:
        arrays, records = zip(*(load_class(name, options.per_class) for name in CLASSES))
        generator = np.random.default_rng(options.seed)
        split_images = {name: [] for name in ["train", "validation", "test"]}
        split_labels = {name: [] for name in split_images}
        indices = {}
        for class_id, images in enumerate(arrays):
            permutation = generator.permutation(options.per_class)
            parts = {"train":permutation[:4000], "validation":permutation[4000:4500], "test":permutation[4500:]}
            indices[CLASSES[class_id]] = {name: rows.tolist() for name, rows in parts.items()}
            for name, rows in parts.items():
                split_images[name].append(images[rows])
                split_labels[name].append(np.full(len(rows), class_id, dtype=np.int64))
        save_json(run_dir / "split_indices.json", indices)
        save_json(run_dir / "dataset_manifest.json", {
            "dataset":"Google Quick, Draw! numpy bitmaps", "license":"CC BY 4.0", "license_url":LICENSE_URL,
            "attribution":"Quick, Draw! Dataset, Google, Inc.", "seed":options.seed,
            "class_order":CLASSES, "levels":LEVELS, "sources":records,
            "preprocessing":"Original uint8 bitmap / 255; white strokes (255), black background (0); NCHW 1x28x28",
            "per_class_split":{"train":4000,"validation":500,"test":500},
        })
        datasets = {}
        for name in split_images:
            x = torch.from_numpy(np.concatenate(split_images[name])).reshape(-1,1,28,28).float().div_(255)
            y = torch.from_numpy(np.concatenate(split_labels[name]))
            datasets[name] = TensorDataset(x,y)
        torch_generator = torch.Generator().manual_seed(options.seed)
        loaders = {name:DataLoader(dataset, batch_size=options.batch_size, shuffle=name=="train",
                                  num_workers=0, generator=torch_generator if name=="train" else None)
                   for name,dataset in datasets.items()}
        model = RuneCnn()
        optimizer = torch.optim.Adam(model.parameters(), lr=0.001, weight_decay=0.0001)
        criterion = nn.CrossEntropyLoss()
        history, best_accuracy, best_state, best_epoch = [], -1.0, None, 0
        for epoch in range(1, options.epochs+1):
            model.train()
            total_loss = correct = total = 0
            for images, labels in loaders["train"]:
                optimizer.zero_grad(set_to_none=True)
                logits = model(images)
                loss = criterion(logits, labels)
                loss.backward()
                optimizer.step()
                total_loss += float(loss.detach())*len(labels)
                correct += int((logits.argmax(1)==labels).sum())
                total += len(labels)
            validation_accuracy, _ = evaluate(model,loaders["validation"])
            row = {"epoch":epoch,"train_loss":total_loss/total,"train_accuracy":correct/total,
                   "validation_accuracy":validation_accuracy,"elapsed_s":round(time.monotonic()-started,2)}
            history.append(row)
            emit(**row)
            save_json(run_dir / "history.json",history)
            if validation_accuracy > best_accuracy:
                best_accuracy, best_state, best_epoch = validation_accuracy, copy.deepcopy(model.state_dict()), epoch
        model.load_state_dict(best_state)
        torch.save(best_state, run_dir / "runes.pt")
        test_accuracy, confusion = evaluate(model,loaders["test"])
        parity_images = torch.stack([datasets["test"][class_id*500+i][0] for class_id in range(6) for i in range(5)])
        parity = export_and_validate(model,parity_images,run_dir)
        metrics = {"seed":options.seed,"class_order":CLASSES,"levels":LEVELS,"device":"cpu",
                   "epochs":options.epochs,"best_epoch_by_validation":best_epoch,
                   "best_validation_accuracy":best_accuracy,"test_accuracy":test_accuracy,
                   "confusion_matrix_rows_actual_columns_predicted":confusion.tolist(),
                   "split_counts":{"train":24000,"validation":3000,"test":3000},
                   "elapsed_s":round(time.monotonic()-started,2),"onnx_parity":parity,
                   "limitations":"Six known classes only; softmax threshold 0.7 is required by the game, not an OOD guarantee."}
        save_json(run_dir / "metrics.json",metrics)
        import matplotlib
        matplotlib.use("Agg")
        import matplotlib.pyplot as plt
        figure, axis = plt.subplots(figsize=(7,6))
        plot = axis.imshow(confusion,cmap="Blues")
        figure.colorbar(plot, ax=axis)
        axis.set(xticks=range(6),yticks=range(6),xticklabels=CLASSES,yticklabels=CLASSES,
                 xlabel="Predicted",ylabel="Actual",title=f"Held-out test accuracy: {test_accuracy:.2%} (n=3000)")
        plt.setp(axis.get_xticklabels(),rotation=35,ha="right")
        for row in range(6):
            for column in range(6):
                axis.text(column,row,str(confusion[row,column]),ha="center",va="center",
                          color="white" if confusion[row,column] > confusion.max()/2 else "black")
        figure.tight_layout()
        figure.savefig(run_dir / "confusion_matrix.png",dpi=170)
        plt.close(figure)
        emit(status="PASS",model=(run_dir/"runes.onnx").relative_to(ROOT).as_posix(),**metrics)
    except Exception as error:
        save_json(run_dir / "FAILED.json",{"error_type":type(error).__name__,"error":str(error),
                  "elapsed_s":round(time.monotonic()-started,2)})
        raise


if __name__ == "__main__":
    main()
