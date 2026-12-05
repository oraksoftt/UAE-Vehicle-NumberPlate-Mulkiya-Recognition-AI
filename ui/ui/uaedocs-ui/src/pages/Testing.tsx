
/* eslint-disable @typescript-eslint/no-explicit-any */

import { useEffect, useRef, useState } from "react";
import {
  Upload,
  Button,
  Card,
  Row,
  Col,
  Tag,
  message,
  Empty,
  Alert,
  Descriptions,
  Input,
  Switch,
  Collapse,
} from "antd";

import {
  InboxOutlined,
  SaveOutlined,
} from "@ant-design/icons";

import type { UploadFile } from "antd";

import { uploadFiles, patchExtraction, getExtraction, type ExtractionResult, } from "../api/client";

const FIELD_LABELS: Record<string, string> = {
  // Plate fields
  emirate: "Emirate / الإمارة",
  codeEn: "Plate Code (EN)",
  codeAr: "Plate Code (AR / الرمز)",
  number: "Plate Number / رقم اللوحة",
  plateColor: "Plate Color / لون اللوحة",
  plateCategory: "Category / الفئة",
  plateType: "Plate Type (EN)",
  plateTypeAr: "Plate Type (AR / صنف اللوحة)",
  notes: "Notes / ملاحظات",

  // Mulkiya front fields
  documentSide: "Card Side / وجه البطاقة",
  placeOfIssue: "Place of Issue / جهة الترخيص",
  plateCode: "Plate Code / رمز اللوحة",
  plateNumber: "Plate Number / رقم اللوحة",
  fullPlate: "Full Plate / اللوحة الكاملة",
  tcNo: "Traffic Code No. / الرمز المروري",
  ownerNameEn: "Owner Name (EN)",
  ownerNameAr: "Owner Name (AR / المالك)",
  nationality: "Nationality / الجنسية",
  regDate: "Reg. Date / تاريخ الترخيص",
  expDate: "Exp. Date / إنتهاء الترخيص",
  insuredBy: "Insured By / مؤمنة لدى",
  insExpDate: "Insurance Exp. / انتهاء التأمين",
  insuranceType: "Insurance Type / نوع التأمين",
  policyNo: "Policy No. / رقم الوثيقة",
  mortgageBy: "Mortgage By / جهة الرهن",
  remarks: "Remarks / ملاحظات",

  // Mulkiya back fields
  chassisNo: "Chassis No. (VIN) / رقم القاعدة",
  engineNo: "Engine No. / رقم المحرك",
  vehicleMakeModel: "Make & Model / نوع المركبة",
  modelYear: "Model Year / سنة الصنع",
  vehicleColor: "Vehicle Color / اللون",
  vehicleType: "Vehicle Body Type / شكل المركبة",
  emptyWeight: "Empty Weight / الوزن فارغة",
  grossWeight: "Gross Weight / الوزن الإجمالي",
  passengers: "Passengers / عدد الركاب",
  originCountry: "Origin Country / بلد الصنع",
};

const RTL_FIELDS = new Set([
  "codeAr",
  "plateTypeAr",
  "ownerNameAr",
]);

export default function Testing() {
  const [fileList, setFileList] = useState<UploadFile[]>([]);
  const [uploading, setUploading] = useState(false);
  const [results, setResults] = useState<ExtractionResult[]>([]);
  const [editingField, setEditingField] = useState<Record<string, string>>({});
  const [savingId, setSavingId] = useState<string | null>(null);
  const [showNullFields, setShowNullFields] = useState(false);
const historyLoaded = useRef(false);

useEffect(() => {
  const params = new URLSearchParams(window.location.search);
  const extractionId = params.get("id");

  if (!extractionId || historyLoaded.current) return;

  historyLoaded.current = true;

  const loadHistory = async () => {
    try {
      setUploading(true);

      const record = await getExtraction(extractionId);

      setResults([record]);

      message.success("Extraction history loaded");
    } catch (error: any) {
      historyLoaded.current = false;

      message.error(
        error?.message || "Failed to load extraction history"
      );
    } finally {
      setUploading(false);
    }
  };

  loadHistory();
}, []);
  // Upload files
  const doUpload = async () => {
    if (fileList.length === 0) return;

    setUploading(true);

    try {
      const files = fileList
        .map((f) => f.originFileObj)
        .filter((f): f is File => Boolean(f));

      if (files.length === 0) {
        message.warning("Please select valid files");
        return;
      }

      const resp = await uploadFiles(files);

      setResults(resp.results);

      message.success(
        `Processed ${resp.results.length} file(s)`
      );

      setFileList([]);
    } catch (e: any) {
      message.error(e?.message || "File upload failed");
    } finally {
      setUploading(false);
    }
  };

  // Handle field editing
  const handleEdit = (
    id: string,
    field: string,
    value: string
  ) => {
    setEditingField((prev) => ({
      ...prev,
      [`${id}.${field}`]: value,
    }));
  };

  // Save corrections
  const saveEdits = async (r: ExtractionResult) => {
    const updates: Record<string, any> = {};
    const updatedKeys: string[] = [];

    Object.keys(editingField).forEach((k) => {
      const dotIdx = k.indexOf(".");
      const id = k.slice(0, dotIdx);
      const field = k.slice(dotIdx + 1);

      if (id === r.id) {
        updates[field] =
          editingField[k] === ""
            ? null
            : editingField[k];

        updatedKeys.push(k);
      }
    });

    if (Object.keys(updates).length === 0) {
      message.info("No changes");
      return;
    }

    setSavingId(r.id);

    try {
      await patchExtraction(
        r.id,
        updates,
        "manual correction"
      );

      message.success("Saved corrections");

      setResults((prev) =>
        prev.map((x) =>
          x.id === r.id
            ? {
                ...x,
                reviewRequired: false,
                fields: {
                  ...x.fields,
                  ...updates,
                },
              }
            : x
        )
      );

      setEditingField((prev) => {
        const next = { ...prev };

        updatedKeys.forEach((key) => delete next[key]);

        return next;
      });
    } catch (e: any) {
      message.error(
        e?.message || "Failed to save corrections"
      );
    } finally {
      setSavingId(null);
    }
  };

  return (
    <div>
      {/* Page Header */}
      <div
        style={{
          display: "flex",
          justifyContent: "space-between",
          alignItems: "center",
          marginBottom: 16,
          flexWrap: "wrap",
          gap: 12,
        }}
      >
        <h2 style={{ margin: 0 }}>
          Testing & Extraction
        </h2>

        <span>
          Show empty/null fields:{" "}
          <Switch
            checked={showNullFields}
            onChange={setShowNullFields}
          />
        </span>
      </div>

      {/* File Upload Section */}
      <Card>
        <Upload.Dragger
          multiple
          accept=".pdf,.docx,.doc,.xlsx,.xls,.png,.jpg,.jpeg,.bmp,.tif,.tiff,.webp"
          beforeUpload={() => false}
          fileList={fileList}
          onChange={({ fileList: fl }) =>
            setFileList(fl)
          }
        >
          <p className="ant-upload-drag-icon">
            <InboxOutlined />
          </p>

          <p className="ant-upload-text">
            Drop files here or click to select
            (UAE Plates, Mulkiya Cards, PDF, Word, Excel)
          </p>

          <p className="ant-upload-hint">
            Mixed types supported. Max 20MB per file.
          </p>
        </Upload.Dragger>

        <Button
          type="primary"
          onClick={doUpload}
          loading={uploading}
          disabled={fileList.length === 0}
          style={{ marginTop: 16 }}
        >
          Upload & Extract{" "}
          {fileList.length > 0
            ? `(${fileList.length})`
            : ""}
        </Button>
      </Card>

      {/* Empty Results */}
      {results.length === 0 && (
        <Empty
          style={{ marginTop: 64 }}
          description="No results yet — upload files above"
        />
      )}

      {/* Extraction Results */}
      {results.map((r) => {
        const visibleEntries = Object.entries(
          r.fields ?? {}
        ).filter(([k, v]) => {
          if (showNullFields) return true;

          if (`${r.id}.${k}` in editingField) {
            return true;
          }

          return (
            v !== null &&
            v !== undefined &&
            String(v).trim() !== ""
          );
        });

        return (
          <Card
            key={r.id}
            style={{
              marginTop: 16,
              borderLeft: r.reviewRequired
                ? "4px solid #faad14"
                : "4px solid #52c41a",
            }}
            title={
              <div
                style={{
                  display: "flex",
                  justifyContent: "space-between",
                  alignItems: "center",
                  flexWrap: "wrap",
                  gap: 8,
                }}
              >
                <span>{r.fileName}</span>

                <span>
                  <Tag
                    color={
                      r.docType === "Plate"
                        ? "blue"
                        : r.docType === "Mulkiya"
                          ? "purple"
                          : "green"
                    }
                  >
                    {r.docType}
                  </Tag>

                  <Tag
                    color={
                      r.status === "Extracted"
                        ? "success"
                        : "error"
                    }
                  >
                    {r.status}
                  </Tag>

                  <Tag
                    color={
                      r.confidence >= 0.85
                        ? "green"
                        : r.confidence >= 0.6
                          ? "orange"
                          : "red"
                    }
                  >
                    Confidence{" "}
                    {(r.confidence * 100).toFixed(1)}%
                  </Tag>

                  {r.reviewRequired && (
                    <Tag color="orange">
                      Review required
                    </Tag>
                  )}

                  <Tag>{r.provider}</Tag>

                  <Tag>{r.durationMs}ms</Tag>
                </span>
              </div>
            }
          >
            {/* Error Message */}
            {r.errorMessage && (
              <Alert
                type="error"
                message={r.errorMessage}
                style={{ marginBottom: 12 }}
              />
            )}

            <Row gutter={16}>
              {/* Extracted Fields */}
              <Col xs={24} lg={14}>
                <Descriptions
                  column={1}
                  bordered
                  size="small"
                  title={`Extracted Fields (${visibleEntries.length} shown)`}
                >
                  {visibleEntries.map(([k, v]) => {
                    const val =
                      editingField[`${r.id}.${k}`] ??
                      (v === null || v === undefined
                        ? ""
                        : typeof v === "object"
                          ? JSON.stringify(v)
                          : String(v));

                    const conf =
                      r.fieldConfidence?.[k];

                    return (
                      <Descriptions.Item
                        key={k}
                        label={
                          <span>
                            {FIELD_LABELS[k] ?? k}{" "}

                            {conf !== undefined &&
                              conf > 0 && (
                                <Tag
                                  color={
                                    conf >= 0.85
                                      ? "green"
                                      : "orange"
                                  }
                                >
                                  {(conf * 100).toFixed(0)}%
                                </Tag>
                              )}
                          </span>
                        }
                      >
                        <Input
                          dir={
                            RTL_FIELDS.has(k)
                              ? "rtl"
                              : "ltr"
                          }
                          value={val}
                          placeholder="null"
                          onChange={(e) =>
                            handleEdit(
                              r.id,
                              k,
                              e.target.value
                            )
                          }
                        />
                      </Descriptions.Item>
                    );
                  })}
                </Descriptions>

                {/* Save Corrections */}
                <Button
                  type="primary"
                  icon={<SaveOutlined />}
                  onClick={() => saveEdits(r)}
                  loading={savingId === r.id}
                  style={{ marginTop: 12 }}
                >
                  Save Corrections
                </Button>
              </Col>

              {/* Raw JSON */}
              <Col xs={24} lg={10}>
                <Card
                  size="small"
                  title="Raw JSON"
                  style={{ height: "100%" }}
                >
                  <Collapse
                    items={[
                      {
                        key: "1",
                        label: "View extracted JSON",
                        children: (
                          <pre
                            style={{
                              whiteSpace: "pre-wrap",
                              wordBreak: "break-word",
                              maxHeight: 500,
                              overflow: "auto",
                              fontSize: 12,
                              margin: 0,
                            }}
                          >
                            {JSON.stringify(
                              r.fields,
                              null,
                              2
                            )}
                          </pre>
                        ),
                      },
                    ]}
                  />

                  <div style={{ marginTop: 12 }}>
                    <Descriptions
                      size="small"
                      column={1}
                      bordered
                    >
                      <Descriptions.Item label="Document">
                        {r.fileName}
                      </Descriptions.Item>

                      <Descriptions.Item label="Document Type">
                        {r.docType}
                      </Descriptions.Item>

                      <Descriptions.Item label="Status">
                        {r.status}
                      </Descriptions.Item>

                      <Descriptions.Item label="Provider">
                        {r.provider}
                      </Descriptions.Item>

                      <Descriptions.Item label="Processing Time">
                        {r.durationMs}ms
                      </Descriptions.Item>

                      <Descriptions.Item label="Confidence">
                        {(r.confidence * 100).toFixed(1)}%
                      </Descriptions.Item>
                    </Descriptions>
                  </div>
                </Card>
              </Col>
            </Row>
          </Card>
        );
      })}
    </div>
  );
}
