using System.Xml.Serialization;
using CabinetInfirmier.XML;

namespace CabinetInfirmier;

// L'étage et le numéro de rue sont facultatifs dans le schéma (minOccurs="0").
//  On a utilisé xsl:if pour tester s'ils existent avant de les afficher : c'est une
//instruction vue en cours et on voit tout de suite la condition. On aurait pu faire
//un template par élément avec xsl:apply-templates, mais comme il n'y a que deux
//cas, on a  préféré rester sur xsl:if qui est plus court à lire 

[Serializable]
[XmlRoot("cabinet", Namespace = "http://www.univ-grenoble-alpes.fr/l3miage/medical")]
public class Cabinet {

    [XmlElement("nom")] public String _NomC { get; set; }
    [XmlElement("adresse")] public Adresse _AdresseC { get; set; }
    [XmlElement("infirmiers")] public Infirmiers _Infirmiers { get; set; }
    [XmlElement("patients")] public Patients _Patients { get; set; }

    public Cabinet() {
        _NomC = String.Empty;
        _AdresseC = new Adresse();
        _Infirmiers = new Infirmiers();
        _Patients = new Patients();
    }

    // XmlRoot pour pouvoir sérialiser une adresse toute seule 

    [XmlRoot("adresse", Namespace = "http://www.univ-grenoble-alpes.fr/l3miage/medical")]
    public class Adresse {

        //  on vérifie que c'est un nombre positif ou nul
        private String _etage;
        [XmlElement("étage")]
        public String _Etage {
            get { return _etage; }
            set {
                if (value != null && (!int.TryParse(value, out int e) || e < 0)) {
                    throw new ArgumentException("Etage invalide");
                }
                _etage = value;
            }
        }

        // le numéro est facultatif  mais s'il existe il doit être positif et non nul
        private String _numero;
        [XmlElement("numéro")]
        public String _Numero {
            get { return _numero; }
            set {
                if (value != null && (!int.TryParse(value, out int num) || num <= 0)) {
                    throw new ArgumentException("Le numéro de rue doit être un entier positif");
                }
                _numero = value;
            }
        }

        [XmlElement("rue")] public String _Rue { get; set; }

        // code postal : 5 chiffres, en String pour garder le 0 devant 

        private String _codePostal;
        [XmlElement("codePostal")]
        public String _CodePostal {
            get { return _codePostal; }
            set {
                if (value.Length != 5 || !int.TryParse(value, out int cp) || cp < 0) {
                    throw new ArgumentException("Le code postal doit avoir 5 chiffres");
                }
                _codePostal = value;
            }
        }

        [XmlElement("ville")] public String _Ville { get; set; }

        public Adresse() {
            _etage = null;
            _numero = null;
            _Rue = String.Empty;
            _codePostal = String.Empty;
            _Ville = String.Empty;
        }
        public override string ToString() {
            String s = "";
            // étage et numéro sont facultatifs
            if (_Etage != null)
                s += "Etage " + _Etage + ", ";
            if (_Numero != null)
                s += _Numero + " ";
            s += _Rue + ", " + _CodePostal + " " + _Ville;
            return s;
        }
    }

    [XmlRoot("infirmiers", Namespace = "http://www.univ-grenoble-alpes.fr/l3miage/medical")]
    public class Infirmiers {
        [XmlElement("infirmier")] public List<Infirmier> listeInfirmier { get; set; }

        public Infirmiers() {
            listeInfirmier = new List<Infirmier>();
        }
        public override string ToString() {
            String s = "";
            int i = 0;
            foreach (var inf in listeInfirmier) {
                s += "Infirmier #" + i + " : " + inf._IdI + " " + inf._PrenomI + " " + inf._NomI + "\n";
                i++;
            }
            return s;
        }
    }

    [XmlRoot("infirmier", Namespace = "http://www.univ-grenoble-alpes.fr/l3miage/medical")]
    public class Infirmier {

        // l'id doit faire 3 chiffres (String pour garder le "001")
        private String _idI;
        [XmlAttribute("id")]
        public String _IdI {
            get { return _idI; }
            set {
                if (value.Length != 3 || !int.TryParse(value, out int id)) {
                    throw new ArgumentException("L'identifiant de l'infirmier doit faire 3 chiffres");
                }
                _idI = value;
            }
            
        }

        [XmlElement("nom")] public String _NomI { get; set; }
        [XmlElement("prénom")] public String _PrenomI { get; set; }

        // la photo est une image png ou jpg

        private String _photo;
        [XmlElement("photo")]
        public String _Photo {
            get { return _photo; }
            set {
                if (!value.EndsWith(".png") && !value.EndsWith(".jpg")) {
                    throw new ArgumentException("La photo doit être un fichier png ou jpg");
                }
                _photo = value;
            }
        }

        public Infirmier() {
            _idI = String.Empty;
            _NomI = String.Empty;
            _PrenomI = String.Empty;
            _photo = String.Empty;
        }
        public override string ToString() {
            return "Infirmier " + _IdI + " : " + _PrenomI + " " + _NomI + " (" + _Photo + ")";
        }
    }

    public class Patients {
        [XmlElement("patient")] public List<Patient> listePatient { get; set; }

        public Patients() {
            listePatient = new List<Patient>();
        }
    }

    public class Patient {
        [XmlElement("nom")] public String _NomP { get; set; }
        [XmlElement("prénom")] public String _PrenomP { get; set; }

        // le sexe c'est M ou F ou Autre
        private String _sexe;
        [XmlElement("sexe")]
        public String _Sexe {
            get { return _sexe; }
            set {
                if (value != "M" && value != "F" && value != "Autre") {
                    throw new ArgumentException("Le sexe doit être M ou F ou Autre");
                }
                _sexe = value;
            }
        }

        [XmlElement("naissance")] public String _Naissance { get; set; }
        
        // numéro de sécu : 15 chiffres et ça commence par 1 ou 2

        private String _numeroP;
        [XmlElement("numéro")]
        public String _NumeroP {
            get { return _numeroP; }
            set {
                if (value.Length != 15 || !long.TryParse(value, out long nss) || (value[0] != '1' && value[0] != '2')) {
                    throw new ArgumentException("Le numéro de sécurité sociale doit faire 15 chiffres");
                }
                _numeroP = value;
            }
        }
        [XmlElement("adresse")] public Adresse _AdresseP { get; set; }
        [XmlElement("visite")] public List<Visite> listeVisite { get; set; }

        public Patient() {
            _NomP = String.Empty;
            _PrenomP = String.Empty;
            _sexe = String.Empty;
            _Naissance = String.Empty;
            _AdresseP = new Adresse();
            _numeroP = String.Empty;
            listeVisite = new List<Visite>();
        }
    }

    public class Visite {
        [XmlAttribute("date")] public String _Date { get; set; }

        // l'intervenant est facultatif (pas encore affecté), sinon c'est un id de 3 chiffres

        private String _intervenant;
        [XmlAttribute("intervenant")]
        public String _Intervenant {
            get { return _intervenant; }
            set {
                if (value != null && (value.Length != 3 || !int.TryParse(value, out int id))) {
                    throw new ArgumentException("L'intervenant doit avoir un id de 3 chiffres");
                }
                _intervenant = value;
            }
        }

        [XmlElement("acte")] public List<Acte> listeActe { get; set; }

        public Visite() {
            _Date = String.Empty;
            _intervenant = null;
            listeActe = new List<Acte>();
        }
    }

    public class Acte {

        private String _idA;
        [XmlAttribute("id")]
        public String _IdA {
            get { return _idA; }
            set {
                if (value.Length != 3 || !int.TryParse(value, out int id)) {
                    throw new ArgumentException("L'id de l'acte doit faire 3 chiffres");
                }
                _idA = value;
            }
        }

        [XmlAttribute("type")] public String _Type { get; set; }

        // lettre-clé : AMI, AIS ou DI
        private String _cle;
        [XmlAttribute("cle")]
        public String _Cle {
            get { return _cle; }
            set {
                if (value != "AMI" && value != "AIS" && value != "DI") {
                    throw new ArgumentException("La lettre-clé doit être AMI, AIS ou DI");
                }
                _cle = value;
            }
        }

        // le coefficient doit être positif

        private float _coef;
        [XmlAttribute("coef")]
        public float _Coef {
            get { return _coef; }
            set {
                if (value <= 0) {
                    throw new ArgumentException("Le coefficient doit être positif");
                }
                _coef = value;
            }
        }

        public Acte() {
            _idA = String.Empty;
            _Type = String.Empty;
            _cle = String.Empty;
        }
    }

    // versions non modifiables (comme final en Java) : on ne peut donner les valeurs qu'à la création
    
    [XmlRoot("adresse", Namespace = "http://www.univ-grenoble-alpes.fr/l3miage/medical")]
    public class AdresseRO {
        [XmlElement("étage")] public String _Etage { get; init; }
        [XmlElement("numéro")] public String _Numero { get; init; }
        [XmlElement("rue")] public String _Rue { get; init; }
        [XmlElement("codePostal")] public String _CodePostal { get; init; }
        [XmlElement("ville")] public String _Ville { get; init; }
    }

    [XmlRoot("infirmier", Namespace = "http://www.univ-grenoble-alpes.fr/l3miage/medical")]
    public class InfirmierRO {
        [XmlAttribute("id")] public String _IdI { get; init; }
        [XmlElement("nom")] public String _NomI { get; init; }
        [XmlElement("prénom")] public String _PrenomI { get; init; }
        [XmlElement("photo")] public String _Photo { get; init; }
    }

    // Le code est dans CabinetXMLReader , on l'appelle ici 
    public void AnalyseGlobale(string filepath) {
        CabinetXMLReader.AnalyseGlobale(filepath);
    }

    public override string ToString() {
        String s = "";
        s += "Cabinet : " + _NomC + "\n";
        s += "Adresse : " + _AdresseC._Rue + ", " + _AdresseC._CodePostal + " " + _AdresseC._Ville + "\n";
        s += "Infirmiers : " + _Infirmiers.listeInfirmier.Count + "\n";
        s += "Patients : " + _Patients.listePatient.Count + "\n";
        return s;
    }
}