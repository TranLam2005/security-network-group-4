document.addEventListener("DOMContentLoaded", function () {
    const tabButtons = document.querySelectorAll(".menu-tab");
    const tabContents = document.querySelectorAll(".tab-content");

    tabButtons.forEach(button => {
        button.addEventListener("click", function () {
            const tabId = this.getAttribute("data-tab");

            tabButtons.forEach(btn => btn.classList.remove("active"));
            tabContents.forEach(tab => tab.classList.remove("active"));

            this.classList.add("active");
            document.getElementById(tabId).classList.add("active");

            sessionStorage.setItem("activeTab", tabId);
        });
    });

    restoreActiveTab();
    restoreFormData();
    autoSaveFormData();
});

const savedFields = [
    "p", "q",
    "publicE", "publicN",
    "privateD", "privateN",
    "signText", "hashValue", "signature",
    "verifyText", "verifySignature", "verifyE", "verifyN"
];

function restoreActiveTab() {
    const activeTab = sessionStorage.getItem("activeTab");

    if (!activeTab) return;

    const button = document.querySelector(`[data-tab="${activeTab}"]`);
    const tab = document.getElementById(activeTab);

    if (button && tab) {
        document.querySelectorAll(".menu-tab").forEach(btn => btn.classList.remove("active"));
        document.querySelectorAll(".tab-content").forEach(item => item.classList.remove("active"));

        button.classList.add("active");
        tab.classList.add("active");
    }
}

function restoreFormData() {
    savedFields.forEach(id => {
        const element = document.getElementById(id);
        const value = sessionStorage.getItem(id);

        if (element && value !== null) {
            element.value = value;
        }
    });
}

function autoSaveFormData() {
    savedFields.forEach(id => {
        const element = document.getElementById(id);

        if (element) {
            element.addEventListener("input", function () {
                sessionStorage.setItem(id, element.value);
            });
        }
    });
}

function saveValue(id, value) {
    const element = document.getElementById(id);

    if (element) {
        element.value = value;
        sessionStorage.setItem(id, value);
    }
}

function clearKeyTab() {
    ["p", "q", "publicE", "publicN", "privateD", "privateN"].forEach(clearField);
}

function clearSignTab() {
    ["signText", "hashValue", "signature"].forEach(clearField);
}

function clearVerifyTab() {
    ["verifyText", "verifySignature", "verifyE", "verifyN"].forEach(clearField);
}

function clearField(id) {
    const element = document.getElementById(id);

    if (element) {
        element.value = "";
    }

    sessionStorage.removeItem(id);
}

async function generatePrimePair() {
    const bits = document.getElementById("primeBits").value;

    try {
        const response = await fetch(`/api/rsa/generate-primes?bits=${bits}`);

        if (!response.ok) {
            alert("Không thể sinh số nguyên tố");
            return;
        }

        const data = await response.json();

        saveValue("p", data.p);
        saveValue("q", data.q);

        alert("Đã sinh P và Q tự động!");
    } catch (error) {
        alert("Lỗi khi sinh P và Q");
        console.error(error);
    }
}

async function createKey() {
    const p = document.getElementById("p").value.trim();
    const q = document.getElementById("q").value.trim();

    if (!p || !q) {
        alert("Vui lòng nhập P và Q");
        return;
    }

    const formData = new FormData();
    formData.append("p", p);
    formData.append("q", q);

    try {
        const response = await fetch("/api/rsa/generate-key", {
            method: "POST",
            body: formData
        });

        if (!response.ok) {
            const message = await response.text();
            alert("Tạo khóa thất bại: " + message);
            return;
        }

        const data = await response.json();

        saveValue("publicE", data.e);
        saveValue("publicN", data.n);
        saveValue("privateD", data.d);
        saveValue("privateN", data.n);

        saveValue("verifyE", data.e);
        saveValue("verifyN", data.n);

        alert("Tạo khóa thành công!");
    } catch (error) {
        alert("Lỗi khi tạo khóa");
        console.error(error);
    }
}

function loadSignFile() {
    const fileInput = document.getElementById("signFile");
    const signText = document.getElementById("signText");

    if (!fileInput || !fileInput.files || fileInput.files.length === 0) {
        alert("Vui lòng chọn file cần tải lên");
        return;
    }

    const file = fileInput.files[0];

    const reader = new FileReader();

    reader.onload = function (event) {
        const content = event.target.result;

        signText.value = content;
        sessionStorage.setItem("signText", content);

        alert("Tải nội dung file thành công!");
    };

    reader.onerror = function () {
        alert("Không thể đọc file");
    };

    reader.readAsText(file, "UTF-8");
}

async function signDocument() {
    const text = document.getElementById("signText").value.trim();
    const d = document.getElementById("privateD").value.trim();
    const n = document.getElementById("privateN").value.trim();

    if (!text) {
        alert("Vui lòng nhập văn bản cần ký hoặc tải file lên");
        return;
    }

    if (!d || !n) {
        alert("Bạn cần tạo khóa trước khi ký văn bản");
        return;
    }

    const formData = new FormData();
    formData.append("text", text);
    formData.append("d", d);
    formData.append("n", n);

    try {
        const response = await fetch("/api/rsa/sign", {
            method: "POST",
            body: formData
        });

        if (!response.ok) {
            const message = await response.text();
            alert("Ký thất bại: " + message);
            return;
        }

        const data = await response.json();

        saveValue("hashValue", data.hash);
        saveValue("signature", data.signature);

        saveValue("verifyText", text);
        saveValue("verifySignature", data.signature);

        alert("Ký văn bản thành công!");
    } catch (error) {
        console.error(error);
        alert("Có lỗi xảy ra khi ký văn bản");
    }
}

async function uploadSignFile() {
    const fileInput = document.getElementById("signFile");

    if (!fileInput || fileInput.files.length === 0) {
        alert("Vui lòng chọn file cần tải lên");
        return;
    }

    const file = fileInput.files[0];

    const formData = new FormData();
    formData.append("file", file);

    try {
        const response = await fetch("/api/rsa/read-file", {
            method: "POST",
            body: formData
        });

        if (!response.ok) {
            const message = await response.text();
            alert("Đọc file thất bại: " + message);
            return;
        }

        const data = await response.json();

        saveValue("signText", data.content);

        alert("Đã tải nội dung file thành công!");
    } catch (error) {
        console.error(error);
        alert("Có lỗi xảy ra khi tải file");
    }
}

function downloadSignature() {
    const signature = document.getElementById("signature").value.trim();

    if (!signature) {
        alert("Chưa có chữ ký để tải xuống. Vui lòng ký văn bản trước.");
        return;
    }

    const blob = new Blob([signature], {
        type: "text/plain;charset=utf-8"
    });

    const url = URL.createObjectURL(blob);

    const a = document.createElement("a");
    a.href = url;
    a.download = "chu-ky-rsa.txt";

    document.body.appendChild(a);
    a.click();

    document.body.removeChild(a);
    URL.revokeObjectURL(url);
}

function uploadSignatureFile() {
    const fileInput = document.getElementById("signatureFile");

    if (!fileInput || fileInput.files.length === 0) {
        alert("Vui lòng chọn file chữ ký");
        return;
    }

    const file = fileInput.files[0];

    const reader = new FileReader();

    reader.onload = function (event) {
        const signatureContent = event.target.result.trim();

        saveValue("verifySignature", signatureContent);

        alert("Tải chữ ký lên thành công!");
    };

    reader.onerror = function () {
        alert("Không thể đọc file chữ ký");
    };

    reader.readAsText(file, "UTF-8");
}

async function uploadVerifyFile() {
    const fileInput = document.getElementById("verifyFile");

    if (!fileInput || fileInput.files.length === 0) {
        alert("Vui lòng chọn file văn bản cần xác nhận");
        return;
    }

    const file = fileInput.files[0];

    const formData = new FormData();
    formData.append("file", file);

    try {
        const response = await fetch("/api/rsa/read-file", {
            method: "POST",
            body: formData
        });

        if (!response.ok) {
            const message = await response.text();
            alert("Đọc file thất bại: " + message);
            return;
        }

        const data = await response.json();

        saveValue("verifyText", data.content);

        alert("Đã tải văn bản cần xác nhận thành công!");
    } catch (error) {
        console.error(error);
        alert("Có lỗi xảy ra khi tải văn bản xác nhận");
    }
}

async function verifyDocument() {
    const text = document.getElementById("verifyText").value.trim();
    const signature = document.getElementById("verifySignature").value.trim();
    const e = document.getElementById("verifyE").value.trim();
    const n = document.getElementById("verifyN").value.trim();

    if (!text) {
        alert("Vui lòng nhập hoặc tải văn bản cần xác nhận");
        return;
    }

    if (!signature) {
        alert("Vui lòng nhập hoặc tải file chữ ký");
        return;
    }

    if (!e || !n) {
        alert("Vui lòng nhập khóa công khai E và N");
        return;
    }

    const formData = new FormData();
    formData.append("text", text);
    formData.append("signature", signature);
    formData.append("e", e);
    formData.append("n", n);

    try {
        const response = await fetch("/api/rsa/verify", {
            method: "POST",
            body: formData
        });

        if (!response.ok) {
            const message = await response.text();
            alert("Xác nhận thất bại: " + message);
            return;
        }

        const data = await response.json();

        if (data.valid === "true" || data.valid === true) {
            alert("Chữ ký hợp lệ. Văn bản chưa bị thay đổi.");
        } else {
            alert("Chữ ký không hợp lệ. Văn bản có thể đã bị thay đổi.");
        }
    } catch (error) {
        console.error(error);
        alert("Có lỗi xảy ra khi xác nhận chữ ký");
    }
}